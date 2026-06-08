# Agent Template Tool — 技術棧決策矩陣

> 每個技術選型的比較、取捨理由、替代方案。
> **原則：開源優先、抽象化設計、Config 驅動切換。**
> v2 — 2026-06-07 修訂（開源審計 + Web UI 重評 + DB/LLM 抽象化）

---

## 一、Agent 框架

### 決策：Microsoft Agent Framework 1.0（MIT）

| 候選 | 優勢 | 劣勢 | 授權 | 評分 |
|------|------|------|------|------|
| **MAF 1.0** ✅ | C# 首要語言、LTS、統一抽象、Graph Workflow、MCP 原生 | 剛發布（2026-04） | MIT | ★★★★★ |
| Semantic Kernel | 成熟（28K★）、MAF 底層 | 正被 MAF 取代 | MIT | ★★★★ |
| LangChain.NET | LangChain 概念移植 | 停更（2024-06） | MIT | ★★ |
| 自建框架 | 完全控制 | 重複造輪子 | — | ★★ |

**取捨理由**：
- MIT 授權，部署於任何客戶環境無限制
- 底層 `Microsoft.Extensions.AI` 的 `IChatClient` 讓 Provider 切換零成本
- 即使 MAF 上層有問題，可退回到 SK 層級，風險可控

**遷移路徑**：先用 SK（成熟）→ 逐步切換到 MAF API → 全面 MAF

---

## 二、LLM Provider 策略

### 決策：統一抽象 + Config 驅動 + 自訂 API 支援

**核心原則**：使用者透過 `appsettings.json` 設定即可切換任何 LLM Provider，無需改程式碼。

### 2.1 支援的 Provider 清單

| Provider | 類型 | NuGet / 接入方式 | IChatClient 支援 |
|----------|------|-----------------|------------------|
| **OpenAI (GPT-4o/4o-mini/o1)** | Cloud API | `OpenAI` | ✅ 原生 |
| **Azure OpenAI** | Cloud API | `Azure.AI.OpenAI` | ✅ 原生 |
| **Anthropic (Claude)** | Cloud API | `Anthropic` | ✅ 原生 |
| **Google Gemini** | Cloud API | `Google.GenAI` | ✅ 原生 |
| **xAI Grok** | Cloud API (OpenAI 相容) | `OpenAI` + 自訂 endpoint | ✅ 透過 OpenAI 相容模式 |
| **GitHub Copilot** | Cloud API | 透過 Copilot API (OpenAI 相容) | ✅ 透過 OpenAI 相容模式 |
| **Ollama** | 本地/自架 | `OllamaSharp` | ✅ 原生 |
| **llama.cpp** | 本地嵌入式 | `LLamaSharp` | ✅ 透過適配器 |
| **vLLM / Text Generation Inference** | 自架伺服器 | OpenAI 相容 API | ✅ 透過 OpenAI 相容模式 |
| **自訂 LLM API** | 任何符合 OpenAI 格式的 API | `OpenAI` + 自訂 base URL | ✅ 透過 OpenAI 相容模式 |

### 2.2 統一抽象架構

```
┌─────────────────────────────────────────────────────────────┐
│                  IChatClient (統一介面)                       │
│  ChatAsync() / StreamAsync() / GetEmbeddings()              │
└──────────────────────────┬──────────────────────────────────┘
                           │
          ┌────────────────┼────────────────┐
          │                │                │
    ┌─────┴─────┐   ┌─────┴─────┐   ┌─────┴─────┐
    │ 官方 SDK   │   │ OpenAI    │   │ 自訂      │
    │ 適配器     │   │ 相容適配器│   │ 適配器    │
    │           │   │           │   │           │
    │ OpenAI    │   │ Grok      │   │ 任何 REST │
    │ Anthropic │   │ Copilot   │   │ API 轉接  │
    │ Gemini    │   │ vLLM      │   │           │
    │ Ollama    │   │ 自訂端點  │   │           │
    │ LLamaSharp│   │           │   │           │
    └───────────┘   └───────────┘   └───────────┘
```

### 2.3 Config 驅動切換

```json
{
  "LlmProviders": {
    "default": "openai",
    "providers": {
      "openai": {
        "type": "openai",
        "apiKey": "${OPENAI_API_KEY}",
        "model": "gpt-4o",
        "planningModel": "gpt-4o",
        "executionModel": "gpt-4o-mini"
      },
      "anthropic": {
        "type": "anthropic",
        "apiKey": "${ANTHROPIC_API_KEY}",
        "model": "claude-sonnet-4-20250514"
      },
      "gemini": {
        "type": "gemini",
        "apiKey": "${GEMINI_API_KEY}",
        "model": "gemini-2.5-pro"
      },
      "grok": {
        "type": "openai-compatible",
        "baseUrl": "https://api.x.ai/v1",
        "apiKey": "${XAI_API_KEY}",
        "model": "grok-3"
      },
      "copilot": {
        "type": "openai-compatible",
        "baseUrl": "https://api.githubcopilot.com",
        "apiKey": "${COPILOT_TOKEN}",
        "model": "gpt-4o"
      },
      "ollama": {
        "type": "ollama",
        "baseUrl": "http://localhost:11434",
        "model": "llama3.1:8b"
      },
      "llama-local": {
        "type": "llama-cpp",
        "modelPath": "./models/llama-3.1-8b-q4.gguf",
        "contextSize": 8192
      },
      "custom-vllm": {
        "type": "openai-compatible",
        "baseUrl": "http://vllm.internal:8000/v1",
        "apiKey": "not-needed",
        "model": "custom-model"
      },
      "custom-api": {
        "type": "custom",
        "adapterClass": "AgentTool.Llm.Adapters.MyCustomLlmAdapter",
        "config": {
          "endpoint": "http://custom-llm.internal/api",
          "authHeader": "X-API-Key",
          "authValue": "${CUSTOM_LLM_KEY}"
        }
      }
    }
  }
}
```

### 2.4 模型分層策略

```
規劃層 (Planning)     → 強模型：GPT-4o / Claude Opus / Gemini Pro
                       用於：意圖識別、複雜推理、報告生成
                       
執行層 (Execution)    → 快模型：GPT-4o-mini / Claude Haiku / Gemini Flash
                       用於：工具參數提取、格式轉換、簡單分類
                       
本地層 (Local)        → Ollama / llama.cpp
                       用於：離線場景、敏感數據、低延遲需求
```

### 2.5 自訂 LLM 適配器介面

```csharp
/// <summary>
/// 實作此介面即可接入任何自訂 LLM API。
/// 系統會自動註冊為 IChatClient。
/// </summary>
public interface ICustomLlmAdapter
{
    /// <summary>完成一次對話呼叫</summary>
    Task<ChatResponse> CompleteAsync(
        ChatRequest request, 
        CancellationToken ct);
    
    /// <summary>串流對話（SSE 回傳）</summary>
    IAsyncEnumerable<ChatStreamChunk> StreamAsync(
        ChatRequest request, 
        CancellationToken ct);
    
    /// <summary>取得 Embedding 向量</summary>
    Task<float[]> GetEmbeddingAsync(
        string text, 
        CancellationToken ct);
    
    /// <summary>列出可用模型</summary>
    Task<IReadOnlyList<ModelInfo>> ListModelsAsync(
        CancellationToken ct);
}
```

---

## 三、關聯式資料庫

### 決策：抽象化 + Config 驅動切換

**核心原則**：系統不綁定特定資料庫。使用者透過 Config 設定使用哪種 RDBMS。

### 3.1 支援的資料庫

| 資料庫 | 授權 | EF Core Provider | 向量支援 | 評分 |
|--------|------|-----------------|----------|------|
| **PostgreSQL** ✅ 預設 | PostgreSQL License (BSD 式) | `Npgsql.EntityFrameworkCore.PostgreSQL` | pgvector 擴展 | ★★★★★ |
| **SQL Server 2025** | 商用（需授權） | `Microsoft.EntityFrameworkCore.SqlServer` | 原生 VECTOR + DiskANN | ★★★★ |
| **MySQL / MariaDB** | GPL / GPL v2 | `Pomelo.EntityFrameworkCore.MySql` | 無原生向量 | ★★★ |
| **Oracle** | 商用（需授權） | `Oracle.EntityFrameworkCore` | Oracle AI Vector Search | ★★★ |
| **SQLite** | Public Domain | `Microsoft.EntityFrameworkCore.Sqlite` | sqlite-vec 擴展 | ★★★ (Desktop) |

### 3.2 抽象化架構

```
┌─────────────────────────────────────────────────────────────┐
│              AgentTool.Data (抽象層)                          │
│                                                               │
│  IRepository<T>          → 通用 CRUD 介面                    │
│  ISessionRepository      → Session 特定操作                  │
│  IMemoryRepository       → 記憶儲存操作                      │
│  IVectorStore            → 向量搜尋抽象                      │
│                                                               │
│  DbContext (EF Core)     → 統一 ORM，Provider 無關           │
└──────────────────────────┬──────────────────────────────────┘
                           │
          ┌────────────────┼────────────────┐
          │                │                │
    ┌─────┴─────┐   ┌─────┴─────┐   ┌─────┴─────┐
    │PostgreSQL │   │SQL Server │   │  MySQL    │
    │+ pgvector │   │2025+向量  │   │           │
    └───────────┘   └───────────┘   └───────────┘
          │                │
    ┌─────┴─────┐   ┌─────┴─────┐
    │  Oracle   │   │  SQLite   │
    │AI Vector  │   │(Desktop)  │
    └───────────┘   └───────────┘
```

### 3.3 Config 驅動切換

```json
{
  "Database": {
    "provider": "postgresql",
    "providers": {
      "postgresql": {
        "connectionString": "Host=localhost;Database=agenttool;Username=app;Password=${DB_PASSWORD}",
        "vectorExtension": "pgvector",
        "vectorDimensions": 3072
      },
      "sqlserver": {
        "connectionString": "Server=localhost;Database=AgentTool;Trusted_Connection=true;TrustServerCertificate=true",
        "vectorSupport": "native",
        "vectorDimensions": 3072
      },
      "mysql": {
        "connectionString": "Server=localhost;Database=agenttool;User=app;Password=${DB_PASSWORD}",
        "vectorSupport": "external-qdrant"
      },
      "oracle": {
        "connectionString": "Data Source=localhost:1521/XEPDB1;User Id=app;Password=${DB_PASSWORD}",
        "vectorSupport": "ai-vector-search"
      },
      "sqlite": {
        "connectionString": "Data Source=agenttool.db",
        "vectorExtension": "sqlite-vec",
        "vectorDimensions": 3072
      }
    }
  }
}
```

### 3.4 DI 註冊邏輯

```csharp
// Program.cs — 根據 Config 自動選擇 Provider
var dbProvider = builder.Configuration["Database:provider"];

builder.Services.AddDbContext<AppDbContext>(options =>
{
    switch (dbProvider)
    {
        case "postgresql":
            options.UseNpgsql(
                builder.Configuration.GetConnectionString("PostgreSQL"),
                npgsql => npgsql.UseVector());
            break;
        case "sqlserver":
            options.UseSqlServer(
                builder.Configuration.GetConnectionString("SqlServer"));
            break;
        case "mysql":
            options.UseMySql(
                builder.Configuration.GetConnectionString("MySQL"),
                ServerVersion.AutoDetect);
            break;
        case "oracle":
            options.UseOracle(
                builder.Configuration.GetConnectionString("Oracle"));
            break;
        case "sqlite":
            options.UseSqlite(
                builder.Configuration.GetConnectionString("SQLite"));
            break;
    }
});
```

### 3.5 向量搜尋策略

| DB Provider | 向量策略 | 說明 |
|-------------|----------|------|
| PostgreSQL | **pgvector 擴展**（內建） | 最成熟的開源向量擴展 |
| SQL Server 2025 | **原生 VECTOR 欄位**（內建） | DiskANN 索引 |
| MySQL | **外部 Qdrant** | MySQL 本身無向量支援，搭配 Qdrant |
| Oracle | **AI Vector Search**（內建） | Oracle 23ai+ |
| SQLite | **sqlite-vec 擴展**（內建） | 輕量嵌入式向量 |

---

## 四、Web UI

### 決策：React 19 + TypeScript + Vite（雙 App 架構）

| 候選 | 開發者佔比 | 部署方式 | SSE 支援 | 生態系 | 授權 | 評分 |
|------|-----------|----------|----------|--------|------|------|
| **React + Vite** ✅ | **44.7%** | 靜態檔案 | ✅ 原生 | 最大 | MIT | ★★★★★ |
| Vue 3 + Vite | 17.6% | 靜態檔案 | ✅ 原生 | 大 | MIT | ★★★★ |
| Svelte 5 + Vite | 7.2% | 靜態檔案 | ✅ 原生 | 中 | MIT | ★★★ |
| Blazor Server | 7% | ASP.NET Core | ⚠️ 需 SignalR | 小 | MIT | ★★ |
| Blazor WASM | 7% | 靜態檔案 (大) | ⚠️ 需 JS interop | 小 | MIT | ★★★ |

### 雙 App 架構：User App + Admin App

**決策理由**：用戶 UI 和維運工具職責差異大，分離後各自專注。共用 `shared` package 避免重複程式碼。

| 維度 | User App (:80) | Admin App (:8080) |
|------|---------------|-------------------|
| **目標用戶** | 一般員工 | 管理員、Skill 開發者、DevOps |
| **核心功能** | 對話、個人 Session、個人設定 | 用戶管理、LLM Provider、Skill/MCP、Log、Metrics |
| **存取範圍** | 外網可達 | 僅內網（或 IP 白名單） |
| **UI 風格** | 純淨、專注對話 | 專業、資訊密集 |
| **部署** | nginx :80 (~25MB) | nginx :8080 (~25MB) |

### Monorepo 結構（pnpm workspace）

```
web/
├── packages/
│   ├── shared/              # 共用：API Client、UI 元件、Types、Hooks
│   ├── user-app/            # 用戶 UI
│   └── admin-app/           # 維運工具
├── package.json
└── pnpm-workspace.yaml
```

### 為什麼不選 Blazor

| 問題 | 影響 |
|------|------|
| **SignalR 依賴 WebSocket** | 客戶端企業代理伺服器、負載均衡器、F5 APM 皆有記錄的失敗案例 |
| **需 Sticky Session** | 多執行個體部署需額外配置親和性 |
| **人才池 7%** vs React 44.7% | 客戶 IT 團隊難以找到維護人員 |
| **WASM 初始下載 1.4MB+** | 客戶端網路可能較慢 |
| **無成熟 Chat UI 元件庫** | React 有 assistant-ui、Vercel AI SDK 等生產級方案 |

### 為什麼選 React + Vite

1. **部署極簡**：`pnpm build` → 靜態檔案 → nginx Docker（~25MB × 2）
2. **SSE 原生支援**：`EventSource` API，所有主流 AI Chat 產品（ChatGPT、Claude、Gemini）都用此方案
3. **人才最廣**：44.7% 開發者使用，客戶 IT 團隊容易維護
4. **生態系最豐**：assistant-ui、shadcn/ui、Recharts、TanStack Query
5. **無 WebSocket 依賴**：SSE 走純 HTTP，穿透所有企業代理和 CDN

### 部署架構

```yaml
# compose.yml — 客戶 IT 團隊看到的配置
services:
  api:
    image: agenttool-api:latest
    ports: ["5000:5000"]
  
  user-app:
    image: agenttool-user:latest    # 25MB nginx
    ports: ["80:80"]
    environment:
      - VITE_API_URL=http://api:5000
  
  admin-app:
    image: agenttool-admin:latest   # 25MB nginx
    ports: ["8080:80"]              # 僅內網可達
    environment:
      - VITE_API_URL=http://api:5000
```

### RBAC 權限系統

**後端為最終防線**，前端路由守衛僅為 UX 優化。

| 角色 | 權限範圍 | API 路徑 |
|------|----------|----------|
| **User** | 對話、個人 Session | `/api/*` |
| **PowerUser** | + 個人 Skill、LLM 偏好 | `/api/*` |
| **Admin** | + 用戶管理、全域 LLM、Log、所有人 Session | `/api/admin/*` |
| **SkillDeveloper** | + 全域 Skill/MCP、Prompt Registry | `/api/skills/*` |
| **DevOps** | + 部署/重啟、Debug、系統健康 | `/api/devops/*` |

認證方式：JWT (自建) / Entra ID / LDAP / SSO (SAML/OIDC) / API Key — 皆可配置。

---

## 五、Desktop UI

### 決策：Avalonia 11.3（MIT）

| 候選 | Win | Mac | Linux | 效能 | 授權 | 評分 |
|------|-----|-----|-------|------|------|------|
| **Avalonia 11.3** ✅ | ✅ | ✅ | ✅ 一等公民 | 快 (Skia) | MIT | ★★★★★ |
| .NET MAUI | ✅ | ✅ | ❌ | 中 | MIT | ★★★ |
| Tauri + React | ✅ | ✅ | ✅ | 快 | MIT/Apache | ★★★★ |
| Uno Platform | ✅ | ✅ | ✅ | 中 | MIT | ★★★★ |

**取捨理由**：
- MIT 授權，商業安全
- 唯一成熟的 .NET 選項同時支援 Linux
- 效能比 MAUI 快 3-6 倍，記憶體用量減半
- 與 Web UI (React) 不共用 UI 層，共用 **API Client 層**（C# SDK）

---

## 六、快取 / Session 熱層

### 決策：Valkey（BSD-3-Clause）替代 Redis

| 候選 | 授權 | 相容性 | 治理 | 評分 |
|------|------|--------|------|------|
| **Valkey** ✅ | **BSD-3-Clause** | Redis 7.2 API 完全相容 | Linux Foundation | ★★★★★ |
| Redis 8 | AGPLv3 (copyleft) | — | Redis Ltd. | ⚠️ 授權風險 |
| Redis 7.2 | BSD-3-Clause | — | Redis Ltd. | ✅ 但已停更 |
| KeyDB | BSD-3-Clause | Redis 相容 | 社群 | ★★★ |

**為什麼不用 Redis**：
- Redis 2024 年改為 RSALv2/SSPLv1（非 OSI 認可）
- Redis 8 雖新增 AGPLv3 選項，但 AGPLv3 是**強 copyleft** — 以網路服務形式提供時需公開修改
- 作為顧問工具部署於客戶環境，AGPL 的 copyleft 義務是法律風險

**Valkey 優勢**：
- BSD-3-Clause — 最寬鬆的授權之一
- Linux Foundation 治理 — AWS、Google、Oracle 支持
- Drop-in replacement — C# 程式碼零修改
- 效能同等或更快

```yaml
# docker-compose.yml
valkey:
  image: valkey/valkey:8-alpine
  ports: ["6379:6379"]
```

---

## 七、向量資料庫

### 決策：Qdrant（Apache 2.0）為主 + DB 內建向量為輔

| 候選 | 授權 | 優勢 | 評分 |
|------|------|------|------|
| **Qdrant** ✅ | Apache 2.0 | 最佳效能、完整 gRPC、DI 整合 | ★★★★★ |
| pgvector | PostgreSQL License | 與 PostgreSQL 整合 | ★★★★ |
| SQL Server 2025 向量 | 商用 | 零額外設施 | ★★★★ |
| sqlite-vec | Public Domain | 嵌入式/Desktop | ★★★ |

**策略**：
- PostgreSQL 用戶 → 優先用 pgvector（零額外設施）
- SQL Server 用戶 → 用原生 VECTOR
- MySQL/Oracle 用戶 → 搭配外部 Qdrant
- Desktop 模式 → sqlite-vec

---

## 八、護欄系統

### 決策：NeMo Guardrails（Apache 2.0）+ LLM Guard（MIT）

| 候選 | 授權 | 優勢 | 評分 |
|------|------|------|------|
| **NeMo Guardrails** ✅ | Apache 2.0 | Colang DSL、對話流控制 | ★★★★ |
| **LLM Guard** ✅ | MIT | 輸入+輸出掃描、PII/注入/毒性 | ★★★★ |
| Guardrails AI | Apache 2.0 | 驗證器 Hub | ★★★ |
| Lakera Guard | 商用 | 亞秒分類器 | ★★★ (非開源) |

---

## 九、遙測與監控

### 決策：OpenTelemetry（Apache 2.0）→ Grafana（AGPLv3）+ Prometheus（Apache 2.0）

| 層級 | 技術 | 授權 | 功能 |
|------|------|------|------|
| **Traces** | OpenTelemetry | Apache 2.0 | Agent 呼叫鏈、工具執行、LLM 延遲 |
| **Metrics** | Prometheus | Apache 2.0 | Token 使用量、成本、成功率 |
| **Logs** | Serilog → Seq / Loki | Apache 2.0 / AGPLv3 | 結構化日誌 |
| **Dashboard** | Grafana | AGPLv3 | 統一視覺化 |

**Grafana AGPLv3 注意**：Grafana 是 AGPLv3，但作為獨立服務使用（不分發/修改），不觸發 copyleft。如需避免，可用 Apache 2.0 授權的替代方案。

---

## 十、容器 Runtime

### 決策：Podman（預設）+ Docker（備選）

| 候選 | Rootless | 授權成本 | GPU 直通 | Compose 相容 | 評分 |
|------|----------|----------|----------|--------------|------|
| **Podman** ✅ | ✅ 預設 | ✅ 免費 | ✅ CDI | ~95% | ★★★★★ |
| Docker | ❌ 需配置 | ⚠️ 250+ 員工需付費 | ✅ --gpus | 100% | ★★★★ |

**為什麼選 Podman**：
- **Rootless 預設**：企業 IT 常限制 root daemon，Podman 通過安全審計無需例外
- **無授權成本**：Docker Desktop 對 250+ 員工組織收費 $9-24/user/mo
- **RHEL 預裝**：Red Hat 2019 年從 RHEL 8+ 移除 Docker，Podman 有官方支援
- **Quadlet + systemd**：容器像標準 Linux 服務，IT 團隊無需學習 Docker 特定管理

**混合部署策略**：
```
開發環境：Docker Desktop（團隊已熟悉）
CI/CD：  podman-compose（免費、rootless）
生產環境：Podman + Quadlet（systemd 原生）
```

**Compose 檔案差異**：
- GPU：`devices: - nvidia.com/gpu=all`（Podman CDI）vs `deploy.resources.reservations.devices`（Docker）
- SELinux：Volume mount 加 `:Z` 後綴
- 其餘完全相同

---

## 十一、開發工具鏈

| 工具 | 用途 | 授權 | 備註 |
|------|------|------|------|
| **Docker Compose** | 本地開發編排 | Apache 2.0 | 替代 .NET Aspire（避免閉源 DCP） |
| **Podman** | 生產容器 Runtime | Apache 2.0 | Rootless 預設、免費、systemd 整合 |
| **Testcontainers** | 整合測試 | MIT | Docker 化依賴，CI 自動啟動 |
| **Rider / VS Code** | IDE | 商用 / MIT | |
| **GitHub Actions** | CI/CD | 免費 (公開倉庫) | |
| **Terraform** | IaC | BSL → OpenTofu (Apache 2.0) | 建議用 **OpenTofu** 替代 Terraform |

**.NET Aspire 替代**：Aspire 的 DCP 元件是閉源的。改用 Docker Compose 進行本地編排，保持完全開源。

---

## 十一、決策總結圖

```
┌─────────────────────────────────────────────────────────────┐
│              Technology Stack Summary (v3 — RBAC + 雙 UI)     │
├─────────────────────────────────────────────────────────────┤
│                                                               │
│  Agent SDK ──────── MAF 1.0 (MIT)                            │
│  LLM Abstraction ── IChatClient (MIT) + 動態模型發現         │
│  LLM Providers ──── OpenAI / Anthropic / Gemini / Grok /     │
│                     Copilot / Ollama / llama.cpp / 自訂 API  │
│  RDBMS ──────────── PostgreSQL ✅ / SQL Server / MySQL /     │
│                     Oracle / SQLite — Config 驅動切換        │
│  Vector Store ───── Qdrant (Apache 2.0) / pgvector / 內建   │
│  Cache ──────────── Valkey (BSD-3) 替代 Redis               │
│  Web UI (User) ──── React 19 + Vite (MIT) — nginx :80      │
│  Web UI (Admin) ─── React 19 + Vite (MIT) — nginx :8080    │
│  Shared Package ─── pnpm monorepo (API Client + Components) │
│  Desktop UI ─────── Avalonia 11.3 (MIT)                     │
│  Backend ────────── ASP.NET Core Minimal API (MIT)          │
│  Auth / RBAC ────── JWT + 角色分級 (User/PowerUser/Admin/   │
│                     SkillDeveloper/DevOps)                   │
│  Guardrails ─────── NeMo (Apache 2.0) + LLM Guard (MIT)    │
│  Telemetry ──────── OpenTelemetry (Apache 2.0) → Grafana   │
│  Dev Orchestration─ Docker Compose (Apache 2.0) / Podman     │
│  Container Runtime─ Podman (Apache 2.0) — rootless default   │
│  Testing ────────── xUnit (Apache 2.0) + Testcontainers     │
│  CI/CD ──────────── GitHub Actions                          │
│  IaC ────────────── OpenTofu (Apache 2.0)                   │
│                                                               │
│  ⚠️ 所有生產依賴均為 OSI 認可開源授權                        │
│  ⚠️ 詳見 OPEN_SOURCE_AUDIT.md                               │
│                                                               │
└─────────────────────────────────────────────────────────────┘
```

---

*決策日期：2026-06-07 v3*
