# Agent Template Tool — 系統架構設計

> 基於 ANALYSIS.md 的結論，定義具體的系統分層、子系統互動、資料流。

---

## 一、整體分層架構

```
┌─────────────────────────────────────────────────────────────────┐
│                        Presentation Layer                        │
│  ┌──────────────┐ ┌──────────────┐ ┌──────────┐ ┌────────────┐ │
│  │  User App     │ │  Admin App   │ │ Avalonia │ │  API       │ │
│  │  (React SPA)  │ │  (React SPA) │ │ Desktop  │ │ Consumers  │ │
│  │  :80          │ │  :8080       │ │          │ │ (3rd Party)│ │
│  │  對話/Session  │ │  維運/管理   │ │          │ │            │ │
│  └──────┬───────┘ └──────┬───────┘ └────┬─────┘ └─────┬──────┘ │
└─────────┼────────────────┼──────────────┼─────────────┼────────┘
          │                │              │             │
          └────────────────┴──────────────┴─────────────┘
                               │  HTTPS + SSE (Server-Sent Events)
┌─────────────────────────────┼───────────────────────────────────┐
│                      API Gateway Layer                           │
│  ┌──────────────────────────┴──────────────────────────────────┐│
│  │  ASP.NET Core Minimal API                                   ││
│  │  ├── Auth (JWT / Entra ID / API Key)                        ││
│  │  ├── RBAC Middleware (角色權限驗證)                         ││
│  │  ├── Rate Limiting                                          ││
│  │  ├── Input Guardrails (PII scan, injection detect)          ││
│  │  └── Request Routing                                        ││
│  │                                                              ││
│  │  /api/*        → [User+]  對話、個人 Session、個人設定      ││
│  │  /api/admin/*  → [Admin+] 用戶管理、全域 LLM、Log、Session  ││
│  │  /api/skills/* → [SkillDev+] Skill/MCP 管理                 ││
│  │  /api/devops/* → [DevOps] 部署、重啟、系統健康              ││
│  └──────────────────────────┬──────────────────────────────────┘│
└─────────────────────────────┼───────────────────────────────────┘
                              │
┌─────────────────────────────┼───────────────────────────────────┐
│                     Agent Runtime Layer                          │
│                                                                  │
│  ┌─────────────┐  ┌──────────────┐  ┌────────────────────────┐ │
│  │  Session     │  │  Context     │  │  Agent Orchestrator    │ │
│  │  Manager     │  │  Assembly    │  │  (MAF Graph Workflow)  │ │
│  │  (狀態機)    │  │  Engine      │  │                        │ │
│  └──────┬──────┘  └──────┬───────┘  └───────────┬────────────┘ │
│         │                │                       │               │
│  ┌──────┴──────┐  ┌──────┴───────┐  ┌───────────┴────────────┐ │
│  │  Compaction  │  │  Prompt      │  │  Skill Registry        │ │
│  │  Pipeline    │  │  Registry    │  │  (YAML + MCP + Hot     │ │
│  │  (分層壓縮)  │  │  (版本管理)  │  │   Reload)              │ │
│  └─────────────┘  └──────────────┘  └───────────┬────────────┘ │
│                                                  │               │
│  ┌───────────────────────────────────────────────┴────────────┐ │
│  │                    Tool Executor Layer                      │ │
│  │  ┌──────────┐ ┌──────────┐ ┌──────────┐ ┌──────────────┐  │ │
│  │  │ API Call  │ │ File I/O │ │ DB Query │ │ Custom MCP   │  │ │
│  │  │ Adapter   │ │ Adapter  │ │ Adapter  │ │ Server       │  │ │
│  │  └──────────┘ └──────────┘ └──────────┘ └──────────────┘  │ │
│  └────────────────────────────────────────────────────────────┘ │
│                                                                  │
│  ┌────────────────────────────────────────────────────────────┐ │
│  │                  Output Guardrails                         │ │
│  │  PII Redaction → Toxicity Filter → Hallucination Check     │ │
│  │  → Compliance Audit → Response Formatting                  │ │
│  └────────────────────────────────────────────────────────────┘ │
└──────────────────────────────────────────────────────────────────┘
                              │
┌─────────────────────────────┼───────────────────────────────────┐
│                      Storage Layer                               │
│                                                                  │
│  ┌──────────────┐  ┌──────────────────────────────┐  ┌─────────┐ │
│  │  Valkey       │  │  RDBMS (Config 驅動切換)     │  │ Qdrant  │ │
│  │  (Hot Tier)   │  │  PostgreSQL ✅ / SQL Server  │  │ (Vector)│ │
│  │  Session 快取 │  │  MySQL / Oracle / SQLite     │  │ 記憶 +  │ │
│  │  TTL ~1hr     │  │  (Cold Tier + 向量擴展)      │  │ RAG     │ │
│  └──────────────┘  └──────────────────────────────┘  └─────────┘ │
│                                                                  │
│  ┌──────────────┐  ┌──────────────┐                             │
│  │  File System  │  │  Blob Store   │                             │
│  │  (YAML/Config)│  │  (報告/附件)  │                             │
│  └──────────────┘  └──────────────┘                             │
└──────────────────────────────────────────────────────────────────┘
```

---

## 二、子系統詳細設計

### 2.1 Session Manager

**職責**：Session 生命週期管理、狀態機驅動、持久化調度。

```
Session 生命週期：
  Create → Active → Idle → Dormant → Resume → Active
                                  ↓
                              Archived

狀態轉換觸發：
  IDLE → RUNNING      : 用戶訊息到達
  RUNNING → WAIT_TOOL : Agent 呼叫工具
  WAIT_TOOL → RUNNING : 工具結果回傳
  RUNNING → COMPLETED : Agent 產生最終回覆
  RUNNING → REQ_HUMAN : 需要人工批准
  REQ_HUMAN → RUNNING : 人工批准後繼續
  任何 → IDLE         : 超時無活動
  IDLE → DORMANT      : 超過 Dormant 閾值（可配置，預設 1hr）
  DORMANT → ACTIVE    : Webhook / 排程喚醒
```

**儲存策略**：
- **Hot Tier (Valkey)**：活躍 Session，Sub-ms 讀取，TTL 1 小時
- **Cold Tier (RDBMS)**：持久化，JSONB 訊息，Valkey TTL 過期後按需載入
  - PostgreSQL（預設）/ SQL Server / MySQL / Oracle / SQLite
- **Archive (RDBMS)**：歷史 Session，壓縮儲存，可透過向量檢索召回

### 2.2 Context Assembly Engine

**職責**：在每次 LLM 呼叫前，組裝最優的 Context Window 內容。

```
輸入：
  - SessionState (歷史訊息、工具結果、狀態)
  - UserMessage (當前訊息)
  - AgentConfig (System Prompt、可用工具、記憶範圍)
  - TokenBudget (模型 Context Window 大小)

處理流程：
  1. 固定區域 (Pinned)
     ├── System Prompt (從 Prompt Registry 取得，版本化)
     ├── Agent 角色定義 (從 Skill YAML 載入)
     └── 釘選上下文 (CLAUDE.md 模式 — 專案慣例、約束)

  2. 動態區域 (Dynamic)
     ├── 檢索記憶 (從 Qdrant 取得，Budget-aware)
     │   └── importance_score = α·similarity + β·recency + γ·dependency
     ├── 近期歷史 (最近 N 輪，或已摘要)
     └── 當前觀察 (最近工具結果 / 用戶訊息)

  3. Token 預算檢查
     ├── < 70% : 正常通過
     ├── 70-85%: 建議壓縮 (Yellow Zone)
     └── ≥ 85% : 強制壓縮 (Red Zone) → 觸發 Compaction Pipeline

輸出：
  - ChatMessage[] (按 KV Cache 友好順序排列)
  - TokenUsage 預估
```

**KV Cache 佈局規則**：
```
[System Prompt]           ← 每次呼叫命中快取
[Pinned Context]          ← 穩定，少變動
[Tool Definitions]        ← 變更時使下游快取全部失效
─────────── cache boundary ───────────
[Retrieved Memories]      ← 每次呼叫變動
[Recent History]
[Current Message]
```

### 2.3 Compaction Pipeline

**職責**：當 Context 超出預算時，由溫和到激進逐層壓縮。

```
Pipeline 執行順序：

Step 1: ToolResultCollapse (低激進)
  → 折疊舊的工具呼叫/結果對為單行摘要
  → 觸發：Tokens > 0x200

Step 2: Summarization (中激進)
  → LLM 摘要較舊的訊息區塊
  → 觸發：Tokens > 0x8000

Step 3: SlidingWindow (高激進)
  → 僅保留最近 N 輪
  → 觸發：Turns > 配置值

Step 4: Truncation (緊急)
  → 丟棄最舊的訊息群組直到預算內
  → 觸發：Groups > 配置值
```

### 2.4 Skill Registry

**職責**：Skill 的註冊、發現、路由、熱更新。

```
Skill 定義 (YAML)：
  metadata:
    id: infra-elk-report
    name: ELK 日誌分析報告
    version: 1.0.0
    description: 查詢 ELK 叢集並產出主機狀況報告
    tags: [infra, elk, monitoring, report]
  
  triggers:
    keywords: [主機狀況, ELK, 日誌分析, 系統健康]
    intent_patterns: ["查詢.*主機.*狀態", "產生.*報告"]
  
  tools:
    - id: elasticsearch-query
      type: mcp
      endpoint: http://localhost:3001/mcp
    - id: grafana-snapshot
      type: api
      endpoint: https://grafana.internal/api/snapshots
  
  rag:
    collections: [infra-runbooks, past-reports]
    max_results: 5
    min_similarity: 0.75
  
  prompts:
    system: |
      你是一個 Infra 監控助手，負責查詢 ELK 叢集日誌...
    decision: |
      根據用戶請求，判斷需要呼叫哪些工具...
    summary: |
      將工具結果整理為結構化報告...
  
  constraints:
    max_tool_calls_per_turn: 5
    allowed_domains: [elasticsearch.internal, grafana.internal]
    require_approval_for: [delete, modify]
```

**熱更新機制**：
```
FileSystemWatcher (agents/ 目錄)
  → 偵測 YAML 變更
  → 驗證 Schema
  → 原子替換 Registry 中的 Skill 定義
  → 不中斷正在執行的 Session（新定義僅影響新 Session）
```

### 2.5 Prompt Registry

**職責**：System Prompt 的版本管理、A/B 測試、動態組裝。

```
六層架構：
  Registry  → 單一真實來源（Prompt 內容、版本、變體）
  Loader    → 啟動時或懶載入讀取 Registry
  Selector  → 決定變體（A/B 權重、分階段發布）
  Renderer  → 替換模板變數 → 最終 Prompt
  Telemetry → 記錄輸入、輸出、延遲、Token、變體 ID
  Guardian  → 監控指標，SLO 違規時自動回滾

版本控制（Git-like）：
  Prompt: "infra-agent-system-prompt"
  Versions: v1 → v2 → v3 → v4
                      │           │
  Labels:    [production]      [staging]

回滾：重新指派 Label ← 一個 API 呼叫，秒級，無需部署
```

### 2.6 Guardrails Pipeline

```
┌─────────────────────────────────────────────────────┐
│                  Input Guardrails                     │
│                                                       │
│  1. Prompt Injection Detection (LLM Guard)           │
│  2. Jailbreak Detection (NeMo Colang rules)          │
│  3. PII Detection & Sanitization                     │
│  4. Input Schema Validation                          │
│  5. Rate Limiting & Abuse Detection                  │
└───────────────────────┬─────────────────────────────┘
                        │ (pass)
                        ▼
                   [Agent Runtime]
                        │
                        ▼
┌─────────────────────────────────────────────────────┐
│                  Output Guardrails                    │
│                                                       │
│  1. PII Redaction (mask emails, phones, IDs)         │
│  2. Toxicity Filter                                  │
│  3. Hallucination Check (factual consistency)        │
│  4. Compliance Audit (domain-specific rules)         │
│  5. Response Format Validation                       │
└───────────────────────┬─────────────────────────────┘
                        │ (pass)
                        ▼
                   [User Response]
```

### 2.7 LLM Provider 動態發現系統

**職責**：自動發現各 Provider 可用模型，支援 UI 動態切換與新增/刪除 Provider。

#### 核心介面

```csharp
public interface IModelDiscoveryProvider
{
    string ProviderName { get; }
    bool SupportsModelListing { get; }
    Task<ModelListResponse> ListModelsAsync(CancellationToken ct = default);
}

public class ModelInfo
{
    public string Id { get; set; }
    public string DisplayName { get; set; }
    public string OwnedBy { get; set; }
    public int? MaxInputTokens { get; set; }      // Context window
    public int? MaxOutputTokens { get; set; }
    public List<string> Capabilities { get; set; } // "vision", "code", "json-mode"
    public ModelStatus? Status { get; set; }       // For local providers
    public PricingInfo? Pricing { get; set; }
}
```

#### Provider 分類與策略

| 類別 | Providers | 策略 |
|------|-----------|------|
| **完全自動發現** | OpenAI, Anthropic, Gemini, xAI, Ollama, vLLM, llama.cpp, Copilot | 呼叫 API，映射回應 |
| **部分自動發現** | Azure OpenAI | Models catalog + 可選 ARM |
| **僅手動配置** | 無 `/v1/models` 的自訂端點 | 用戶配置列表 |
| **混合** | 任何 OpenAI 相容 | 嘗試 `/v1/models`，失敗則手動 |

#### 各 Provider API Endpoint

| Provider | Endpoint | Auth | 回傳能力 |
|----------|----------|------|----------|
| OpenAI | `GET /v1/models` | Bearer Token | ❌ 基本 |
| Anthropic | `GET /v1/models` | X-Api-Key | ✅ 豐富（context, vision, thinking） |
| Gemini | `GET /v1beta/models` | API Key (query) | ✅ 完整元數據 |
| xAI | `GET /v1/models` + `/v1/language-models` | Bearer Token | ✅ Modalities + pricing |
| Ollama | `GET /api/tags` | None | ✅ Architecture, quantization |
| vLLM | `GET /v1/models` | None/Bearer | ⚠️ 最小 |
| llama.cpp | `GET /v1/models` | None/Bearer | ✅ GGUF 元數據 + 狀態 |
| Copilot | `GET {endpoints.api}/models` | Bearer (JWT) | ✅ 優秀（limits, policies） |
| Azure OpenAI | `GET /openai/models` + ARM for deployments | api-key + ARM | ✅ Capabilities |

#### 快取策略

| Provider | 快取時間 | 原因 |
|----------|----------|------|
| OpenAI / Anthropic / Gemini / xAI | 1 小時 | 模型列表穩定 |
| Azure OpenAI | 5 分鐘 | Deployments 透過 ARM 變更 |
| Ollama / llama.cpp | 30 秒 | 用戶頻繁 pull/remove 模型 |
| vLLM | 直到模型 load/unload | 僅伺服器重啟時變更 |
| GitHub Copilot | ~25 分鐘 | JWT 生命週期 |

#### UI 互動流程

```
用戶點擊「新增 Provider」
  ↓
選擇 Provider 類型（OpenAI / Anthropic / Ollama / 自訂...）
  ↓
輸入 API Key / Endpoint
  ↓
系統自動呼叫 ListModelsAsync()
  ↓
顯示可用模型清單（含能力、context window）
  ↓
用戶勾選要啟用的模型
  ↓
儲存至 Config（可選：同步至資料庫）
```

#### 已知缺口與緩解

1. **Azure OpenAI Deployments**：資料平面 API 已退役，需 ARM。緩解：讓用戶提供 Azure 憑證或手動配置 deployment 名稱。
2. **無 `/v1/models` 的自訂端點**：緩解：嘗試呼叫，捕獲 404，讓用戶手動新增。
3. **LLamaSharp（進程內）**：無 HTTP 端點。緩解：掃描配置的模型目錄。
4. **GitHub Copilot**：需 OAuth → JWT 交換。緩解：實作完整 token 交換，快取 JWT。

### 2.8 認證與權限系統（RBAC）

**職責**：用戶身份驗證、角色分級、功能權限控制。雙 UI 架構（User App + Admin App）共用同一後端 RBAC。

#### 角色定義

| 角色 | 權限範圍 | 典型使用者 |
|------|----------|-----------|
| **User** | 對話、查看/刪除自己的 Session | 一般員工 |
| **PowerUser** | User + 自訂個人 Skill、切換 LLM 偏好 | 進階使用者 |
| **Admin** | PowerUser + 管理所有用戶權限、查看/刪除任何人的 Session、切換全域 LLM Provider、查看系統 Log、查看 Token 用量/成本 | 部門主管、IT 管理員 |
| **SkillDeveloper** | PowerUser + 管理全域 Skill/MCP、管理 Prompt Registry | Skill 開發人員 |
| **DevOps** | Admin + 部署/重啟服務、開發者模式（Debug）、系統健康監控 | 維運工程師 |

#### 權限矩陣

| 功能 | User | PowerUser | Admin | SkillDev | DevOps |
|------|------|-----------|-------|----------|--------|
| 對話 (Chat) | ✅ | ✅ | ✅ | ✅ | ✅ |
| 查看自己的 Session | ✅ | ✅ | ✅ | ✅ | ✅ |
| 刪除自己的 Session | ✅ | ✅ | ✅ | ✅ | ✅ |
| 切換個人 LLM 偏好 | — | ✅ | ✅ | ✅ | ✅ |
| 自訂個人 Skill | — | ✅ | ✅ | ✅ | ✅ |
| 管理所有用戶權限 | — | — | ✅ | — | — |
| 查看/刪除任何人的 Session | — | — | ✅ | — | ✅ |
| 切換全域 LLM Provider | — | — | ✅ | — | ✅ |
| 新增/刪除 Provider 配置 | — | — | ✅ | — | ✅ |
| 查看系統 Log | — | — | ✅ | — | ✅ |
| 查看 Token 用量/成本 | — | — | ✅ | — | ✅ |
| 管理全域 Skill / MCP | — | — | ✅ | ✅ | — |
| 管理 Prompt Registry | — | — | — | ✅ | — |
| 部署/重啟服務 | — | — | — | — | ✅ |
| 開發者模式 (Debug) | — | — | — | — | ✅ |

#### 後端 RBAC 實作

```csharp
// 角色定義
public enum UserRole
{
    User = 0,
    PowerUser = 1,
    Admin = 2,
    SkillDeveloper = 3,
    DevOps = 4
}

// API 端點權限分組
var userGroup = app.MapGroup("/api")
    .RequireAuthorization(policy => policy.RequireRole(
        UserRole.User, UserRole.PowerUser, 
        UserRole.Admin, UserRole.SkillDeveloper, UserRole.DevOps));

userGroup.MapChatEndpoints();           // 對話
userGroup.MapSessionEndpoints();        // 個人 Session（自動過濾 user_id）
userGroup.MapPersonalSkillEndpoints();  // 個人 Skill [PowerUser+]

var adminGroup = app.MapGroup("/api/admin")
    .RequireAuthorization(policy => policy.RequireRole(
        UserRole.Admin, UserRole.DevOps));

adminGroup.MapUserManagementEndpoints();    // 用戶 CRUD + 角色指派
adminGroup.MapGlobalLlmEndpoints();         // 全域 LLM Provider 管理
adminGroup.MapSystemLogEndpoints();         // 系統 Log 查詢
adminGroup.MapMetricsEndpoints();           // Token 用量/成本
adminGroup.MapAllSessionEndpoints();        // 所有人的 Session

var skillGroup = app.MapGroup("/api/skills")
    .RequireAuthorization(policy => policy.RequireRole(
        UserRole.Admin, UserRole.SkillDeveloper));

skillGroup.MapGlobalSkillEndpoints();       // 全域 Skill CRUD
skillGroup.MapMcpServerEndpoints();         // MCP Server 管理
skillGroup.MapPromptRegistryEndpoints();    // Prompt 版本管理

var devopsGroup = app.MapGroup("/api/devops")
    .RequireAuthorization(policy => policy.RequireRole(UserRole.DevOps));

devopsGroup.MapDeploymentEndpoints();       // 部署/重啟
devopsGroup.MapHealthEndpoints();           // 系統健康
devopsGroup.MapDebugEndpoints();            // 開發者模式
```

#### Session 資料隔離

```csharp
// 一般用戶 — 自動注入 user_id 過濾
public class SessionRepository : ISessionRepository
{
    public async Task<List<Session>> GetMySessionsAsync(
        ClaimsPrincipal user, int page, int size)
    {
        var userId = user.FindFirst("sub")?.Value;
        return await _db.Sessions
            .Where(s => s.UserId == userId)  // 只能看自己的
            .OrderByDescending(s => s.LastActivity)
            .Skip(page * size).Take(size)
            .ToListAsync();
    }

    // Admin/DevOps — 可看所有人的
    public async Task<List<Session>> GetAllSessionsAsync(
        string? filterUserId, int page, int size)
    {
        var query = _db.Sessions.AsQueryable();
        if (filterUserId != null)
            query = query.Where(s => s.UserId == filterUserId);
        return await query
            .OrderByDescending(s => s.LastActivity)
            .Skip(page * size).Take(size)
            .ToListAsync();
    }
}
```

#### 認證方式支援

| 方式 | 用途 | 適用場景 |
|------|------|----------|
| **JWT (自建)** | 內建帳號密碼 + JWT 簽發 | 小型部署、無外部 IdP |
| **Entra ID (Azure AD)** | OAuth 2.0 / OIDC | Azure 企業客戶 |
| **LDAP / AD** | 企業目錄整合 | 傳統企業 |
| **API Key** | 程式化存取 | 3rd Party API 消費者 |
| **SSO (SAML/OIDC)** | 單一登入 | 大型企業統一認證 |

#### 雙 UI 架構

```
┌──────────────────────────────────────────────────────────────┐
│  web/ (pnpm monorepo)                                        │
│                                                               │
│  packages/shared/          ← 共用程式碼                       │
│  ├── components/           DataTable, Modal, Chart, ChatBubble│
│  ├── api/                  API Client SDK + SSE Handler        │
│  ├── types/                TypeScript 類型定義                │
│  ├── hooks/                useAuth, useSSE, useModels         │
│  └── utils/                Token 計算、日期格式化             │
│                                                               │
│  packages/user-app/        ← 用戶 UI (nginx :80)             │
│  ├── pages/                                                   │
│  │   ├── ChatPage         對話主頁面                         │
│  │   ├── SessionsPage     個人 Session 歷史                  │
│  │   ├── SettingsPage     個人設定（LLM 偏好、通知）         │
│  │   └── SkillsPage       個人 Skill 管理 [PowerUser+]       │
│  ├── components/          ChatPanel, AgentOverlay, Canvas     │
│  └── Dockerfile           nginx 靜態部署 (~25MB)             │
│                                                               │
│  packages/admin-app/       ← 維運工具 (nginx :8080)          │
│  ├── pages/                                                   │
│  │   ├── DashboardPage    系統概覽（用量、健康、告警）       │
│  │   ├── UsersPage        用戶管理 + 角色指派                │
│  │   ├── LlmProvidersPage Provider 管理 + 模型發現           │
│  │   ├── SkillsPage       全域 Skill / MCP 管理              │
│  │   ├── SessionsPage     所有用戶 Session 查詢/刪除         │
│  │   ├── LogsPage         系統 Log 查詢                      │
│  │   ├── MetricsPage      Token 用量 / 成本分析              │
│  │   ├── PromptsPage      Prompt Registry 版本管理           │
│  │   └── DevOpsPage       部署/重啟/Debug [DevOps only]      │
│  ├── components/          LogViewer, UserTable, ModelCard     │
│  └── Dockerfile           nginx 靜態部署 (~25MB)             │
│                                                               │
│  package.json              pnpm workspace                     │
│  pnpm-workspace.yaml                                          │
└──────────────────────────────────────────────────────────────┘
```

#### 部署隔離策略

```
選項 A：同主機不同 Port（小型部署）
  User App  → nginx :80    (外網可達)
  Admin App → nginx :8080  (僅內網可達)

選項 B：同 Port 不同 Path Prefix（最簡部署）
  User App  → nginx :443 /           (外網)
  Admin App → nginx :443 /admin/     (可加 IP 白名單)

選項 C：不同主機/域名（大型部署）
  User App  → chat.company.com       (外網)
  Admin App → admin.internal.company.com  (僅內網)
```

#### 前端路由守衛

```typescript
// shared/hooks/useAuth.ts
export function useAuth() {
  const { user, roles } = useAuthContext();
  
  const can = (requiredRole: UserRole) => 
    roles.includes(requiredRole) || 
    roleHierarchy[requiredRole].some(r => roles.includes(r));
  
  return { user, roles, can };
}

// Admin App 路由守衛
<Route path="/admin/users" element={
  <RequireRole role="admin">
    <UsersPage />
  </RequireRole>
} />

// 注意：前端守衛僅為 UX 優化
// 最終安全防線在後端 RBAC Middleware
```

---

## 三、資料流

### 3.1 典型對話流程

```
User Message
  │
  ├─→ [Input Guardrails] ──→ 攔截 → Error Response
  │
  ├─→ [Session Manager] ──→ Load/Create Session
  │
  ├─→ [Context Assembly Engine]
  │     ├── Load System Prompt (Prompt Registry)
  │     ├── Retrieve Memories (Qdrant)
  │     ├── Load Recent History (Valkey/RDBMS)
  │     └── Check Token Budget → Compaction if needed
  │
  ├─→ [Agent Orchestrator (MAF)]
  │     ├── Intent Detection (LLM call #1)
  │     ├── Skill Routing (Skill Registry)
  │     ├── Tool Execution (MCP/API adapters)
  │     │     └── 可能多輪 tool call → result 循環
  │     └── Response Generation (LLM call #2)
  │
  ├─→ [Output Guardrails] ──→ 攔截 → Retry/Sanitize
  │
  ├─→ [Session Manager] ──→ Persist messages + checkpoint
  │
  ├─→ [Memory Writer] ──→ Async: extract facts → Qdrant
  │
  └─→ [Response to User] (SSE streaming)
```

### 3.2 記憶寫入流程（非同步）

```
Agent Response 完成後（不阻塞回應）：
  │
  ├─→ Fact Extractor (LLM call, async)
  │     └── 從對話中提取結構化事實
  │         { entity, relation, value, confidence, timestamp }
  │
  ├─→ Deduplication Check
  │     └── 向量相似度 > 0.95 → 更新現有記錄
  │         否則 → 新增記錄
  │
  ├─→ Qdrant Upsert
  │     └── embedding + payload (session_id, user_id, category, timestamp)
  │
  └─→ Session Summary Update
        └── 更新 Session 元資料（主題、關鍵實體、最後活動時間）
```

---

## 四、部署架構

### 4.1 開發環境（單機 Docker Compose）

```
┌─────────────────────────────────────────┐
│  Developer Machine (Win/Mac/Linux)       │
│                                          │
│  ┌──────────────────────────────────┐   │
│  │  Docker/Podman Compose (開源)    │   │
│  │  ├── Agent API (ASP.NET Core)    │   │
│  │  ├── Qdrant (Apache 2.0)         │   │
│  │  ├── Valkey (BSD-3)              │   │
│  │  ├── PostgreSQL (BSD 式)         │   │
│  │  ├── Ollama (Local LLM)          │   │
│  │  ├── User App (Vite dev :5173)   │   │
│  │  └── Admin App (Vite dev :5174)  │   │
│  └──────────────────────────────────┘   │
│                                          │
│  ┌──────────────────────────────────┐   │
│  │  Avalonia Desktop App (Debug)    │   │
│  └──────────────────────────────────┘   │
└─────────────────────────────────────────┘
```

### 4.2 生產環境（客戶端部署）

```
┌───────────────────────────────────────────────────────────────┐
│  Client Site Deployment (Podman Compose)                       │
│                                                                │
│  ┌──────────┐  ┌──────────┐                                   │
│  │  nginx    │  │  nginx    │     ┌──────────────────────────┐│
│  │ User App  │  │ Admin App │     │  ASP.NET Core API        ││
│  │ :80       │  │ :8080     │────▶│  ├── Auth + RBAC         ││
│  │ (外網)    │  │ (內網)    │ API │  ├── Agent Runtime (MAF) ││
│  └──────────┘  └──────────┘     │  ├── Guardrails          ││
│                                  │  ├── MCP Tool Servers    ││
│                                  │  └── SSE Streaming       ││
│                                  └──────────┬───────────────┘│
│                                             │                 │
│  ┌──────────┐ ┌──────────────┴───┐ ┌──────────────┐         │
│  │  Valkey   │ │  RDBMS           │ │  Qdrant      │         │
│  │  (快取)   │ │  PostgreSQL ✅   │ │  (向量)      │         │
│  │           │ │  / SQL Server    │ │              │         │
│  │           │ │  / MySQL/Oracle  │ │              │         │
│  └──────────┘ └──────────────────┘ └──────────────┘         │
│                                                                │
│  ┌──────────────────────────────────────────────────────┐     │
│  │  LLM Provider (動態發現 + Config 驅動)               │     │
│  │  OpenAI / Anthropic / Gemini / Ollama /              │     │
│  │  Grok / Copilot / llama.cpp / 自訂 API               │     │
│  └──────────────────────────────────────────────────────┘     │
└───────────────────────────────────────────────────────────────┘
```
┌─────────────────────────────────────────────────────┐
│  Client Site Deployment (Docker Compose)             │
│                                                      │
│  ┌──────────┐     ┌──────────────────────────────┐  │
│  │  nginx    │────▶│  ASP.NET Core API            │  │
│  │ (React    │API  │  ├── Agent Runtime (MAF)     │  │
│  │  SPA,     │     │  ├── Guardrails              │  │
│  │  ~25MB)   │     │  ├── MCP Tool Servers        │  │
│  └──────────┘     │  └── SSE Streaming            │  │
│                    └──────────┬───────────────────┘  │
│                               │                      │
│  ┌──────────┐ ┌──────────────┴───┐ ┌──────────────┐│
│  │  Valkey   │ │  RDBMS           │ │  Qdrant      ││
│  │  (快取)   │ │  PostgreSQL ✅   │ │  (向量)      ││
│  │           │ │  / SQL Server    │ │              ││
│  │           │ │  / MySQL/Oracle  │ │              ││
│  └──────────┘ └──────────────────┘ └──────────────┘│
│                                                      │
│  ┌──────────────────────────────────────────────┐   │
│  │  LLM Provider (Config 驅動)                  │   │
│  │  OpenAI / Anthropic / Gemini / Ollama /      │   │
│  │  Grok / Copilot / llama.cpp / 自訂 API       │   │
│  └──────────────────────────────────────────────┘   │
└─────────────────────────────────────────────────────┘
```

---

## 五、Solution 結構

```
AgentTool/
├── AgentTool.sln
├── src/
│   ├── AgentTool.Core/              # Class Library (net10.0)
│   │   ├── Models/                  # LlmMessage, SessionState, etc.
│   │   ├── Configuration/           # Settings POCOs
│   │   ├── Services/                # TokenEstimator, etc.
│   │   └── Abstractions/            # ITool, ISkill, IMemoryStore
│   │
│   ├── AgentTool.Api/               # ASP.NET Core Minimal API
│   │   ├── Endpoints/               # /api, /api/admin, /api/skills, /api/devops
│   │   ├── Middleware/              # Auth, RBAC, RateLimit, Guardrails
│   │   ├── Auth/                    # JWT 簽發、角色管理、SSO 整合
│   │   ├── Services/                # AgentOrchestrator, SessionManager
│   │   ├── Llm/                     # IChatClient 適配器 + 模型發現
│   │   ├── Data/                    # EF Core DbContext + Repository 實作
│   │   ├── Skills/                  # Built-in Skill adapters
│   │   ├── agents/                  # YAML Skill definitions
│   │   ├── Program.cs               # DI + Config 驅動 Provider 選擇
│   │   └── appsettings.json
│   │
│   └── AgentTool.Desktop/           # Avalonia Desktop App
│       ├── Views/                   # MainWindow, ChatView, SettingsView
│       ├── ViewModels/              # MVVM ViewModels
│       └── Services/                # API Client, Local Cache
│
├── web/                             # pnpm monorepo (React 19 + TypeScript)
│   ├── packages/
│   │   ├── shared/                  # 共用程式碼
│   │   │   ├── components/          # DataTable, Modal, Chart, ChatBubble
│   │   │   ├── api/                 # API Client SDK + SSE Handler
│   │   │   ├── types/               # TypeScript 類型定義
│   │   │   ├── hooks/               # useAuth, useSSE, useModels
│   │   │   └── utils/               # Token 計算、日期格式化
│   │   │
│   │   ├── user-app/                # 用戶 UI (nginx :80)
│   │   │   ├── pages/               # Chat, Sessions, Settings, Skills
│   │   │   ├── components/          # ChatPanel, AgentOverlay, Canvas
│   │   │   └── Dockerfile           # nginx 靜態部署 (~25MB)
│   │   │
│   │   └── admin-app/               # 維運工具 (nginx :8080)
│   │       ├── pages/               # Dashboard, Users, LLM, Skills,
│   │       │                        # Sessions, Logs, Metrics, DevOps
│   │       ├── components/          # LogViewer, UserTable, ModelCard
│   │       └── Dockerfile           # nginx 靜態部署 (~25MB)
│   │
│   ├── package.json                 # pnpm workspace
│   └── pnpm-workspace.yaml
│
├── skills/                          # 場景 Skill 套件
│   ├── infra-monitoring/            # Infra Agent Skills
│   │   ├── elk-query/
│   │   ├── grafana-snapshot/
│   │   └── report-generator/
│   ├── trading-analysis/            # Trading Agent Skills
│   │   ├── market-data/
│   │   ├── indicator-engine/
│   │   └── backtest-runner/
│   └── manufacturing-analysis/      # Manufacturing Agent Skills
│       ├── data-collector/
│       ├── simulator/
│       └── process-evaluator/
│
├── tests/
│   ├── AgentTool.Core.Tests/
│   ├── AgentTool.Api.Tests/
│   └── AgentTool.Integration.Tests/
│
├── docs/
│   ├── ANALYSIS.md → ../../ANALYSIS.md
│   └── API.md
│
├── compose.yml                      # Podman/Docker Compose (統一)
├── README.md → ../../README.md
├── ARCHITECTURE.md → ../../ARCHITECTURE.md (this file)
└── PROJECT_HANDOFF.md
```

---

*架構設計日期：2026-06-07*
