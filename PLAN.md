# Agent Template Tool — 實作規劃

> 1 人開發、MVP 含 Skill + RAG 的完整實作路線圖。
> 建立日期：2026-06-07

---

## 一、總覽

### MVP 定義

第一個可交付版本包含：

| 功能 | 說明 |
|------|------|
| 對話 (Chat) | SSE 串流、多輪對話、Session 持久化 |
| LLM 動態切換 | 多 Provider 支援、UI 動態發現模型、即時切換 |
| 登入 + RBAC | JWT 認證、5 級角色權限 |
| Skill 引擎 | YAML 定義、動態載入、工具呼叫 |
| RAG | 向量檢索、文件匯入、上下文注入 |
| User App | 對話界面、Session 歷史、個人設定 |
| Admin App | 用戶管理、LLM Provider、Skill 管理、Log |

### 時程總覽

```
Week  1  2  3  4  5  6  7  8  9  10  11  12  13  14  15  16
      ├──────────┤ ✅
      P0: 骨架建立
               ├──────────────┤ ✅
               P1: 核心基礎
                        ├────────────┤ ✅
                        P2: Session + Context
                                 ├──────────────────┤ ✅
                                 P3: Skill 引擎 + RAG
                                          ├────────────┤ ✅
                                          P4: User App
                                                   ├────────────┤
                                                   P5: Admin App
                                                            ├────────┤
                                                            P6: 護欄+收尾
      ────────────────────────────────────────────────────────────────
      ▲ MVP (v0.5.0) ✅ Phase 0-4 完成                    ▲ v0.2.0
```

**目前進度**：Phase 0-4 已完成 (v0.5.0)，剩餘 Phase 5-6 (Admin App + 護欄收尾)

---

## 二、Phase 詳細規劃

### Phase 0：專案骨架（Week 1）

**目標**：建立完整的專案結構，確保所有工具鏈可正常運行。

| # | 任務 | 產出 | 估時 |
|---|------|------|------|
| 0.1 | 建立 .NET Solution（Core + Api + Desktop） | `AgentTool.sln` + 3 個 .csproj | 2h |
| 0.2 | 建立 pnpm monorepo（shared + user-app + admin-app） | `web/` 目錄 + workspace 配置 | 2h |
| 0.3 | 撰寫 compose.yml（API + PostgreSQL + Valkey + Qdrant + Ollama + nginx ×2） | 可 `podman compose up` 啟動全部服務 | 3h |
| 0.4 | 配置 CI（GitHub Actions：build + test + lint） | `.github/workflows/ci.yml` | 2h |
| 0.5 | 建立 AGENT.md + PROJECT_HANDOFF.md | AI 輔助開發的上下文文件 | 1h |

**里程碑**：`podman compose up` 可啟動所有服務（即使 API 只回傳 "Hello World"）

**依賴**：無

---

### Phase 1：核心基礎（Week 2-3）

**目標**：LLM 串接通、認證通、資料庫通。

| # | 任務 | 產出 | 估時 | 依賴 |
|---|------|------|------|------|
| 1.1 | AgentTool.Core：Models（LlmMessage, SessionState, TokenUsage） | Core/Models/*.cs | 3h | 0.1 |
| 1.2 | AgentTool.Core：Configuration POCOs（ChatMemorySettings, LlmProviderSettings） | Core/Configuration/*.cs | 2h | — |
| 1.3 | 移植 TokenEstimator.cs（從 AI_Tool 0.0.3.1） | Core/Services/TokenEstimator.cs | 1h | — |
| 1.4 | IChatClient Pipeline：OpenAI + Anthropic + Ollama 適配 | Api/Llm/ChatClientFactory.cs | 4h | 1.1 |
| 1.5 | LLM Provider 動態發現：IModelDiscoveryProvider + 各 Provider 實作 | Api/Llm/Discovery/*.cs | 6h | 1.4 |
| 1.6 | 自訂 LLM 適配器介面（ICustomLlmAdapter） | Api/Llm/ICustomLlmAdapter.cs | 2h | 1.4 |
| 1.7 | JWT 認證：註冊/登入/Token 刷新 | Api/Auth/*.cs + Endpoints | 4h | — |
| 1.8 | RBAC Middleware：角色定義 + RequireRole 策略 | Api/Middleware/RbacMiddleware.cs | 3h | 1.7 |
| 1.9 | DB 抽象層：EF Core DbContext + Config 驅動 Provider 切換 | Api/Data/AppDbContext.cs + Program.cs | 4h | — |
| 1.10 | DB Migration：Users, Sessions, Messages, Providers 表 | Migrations/ | 2h | 1.9 |
| 1.11 | API Endpoints：`/api/auth/*`, `/api/models`, `/api/health` | Api/Endpoints/*.cs | 3h | 1.4-1.10 |

**里程碑**：
- `POST /api/auth/register` + `POST /api/auth/login` → JWT
- `GET /api/models` → 動態列出 Ollama/OpenAI 可用模型
- `POST /api/chat`（基本版，無 Session 持久化）→ LLM 回覆

**依賴**：Phase 0

---

### Phase 2：Session + Context（Week 4-5）

**目標**：多輪對話、Session 持久化、Context 管理、SSE 串流。

| # | 任務 | 產出 | 估時 | 依賴 |
|---|------|------|------|------|
| 2.1 | Session Manager：狀態機（IDLE→RUNNING→WAIT_TOOL→COMPLETED） | Api/Services/SessionManager.cs | 6h | 1.9 |
| 2.2 | Valkey 整合：Session 熱層快取（TTL 1hr） | Api/Services/ValkeySessionCache.cs | 3h | 2.1 |
| 2.3 | Session Repository：CRUD + user_id 隔離 | Api/Data/SessionRepository.cs | 3h | 1.10 |
| 2.4 | Context Assembly Engine：Token Budget + KV Cache 佈局 | Api/Services/ContextAssemblyEngine.cs | 6h | 1.3, 2.1 |
| 2.5 | Compaction Pipeline：ToolResultCollapse → Summarization → SlidingWindow → Truncation | Api/Services/CompactionPipeline.cs | 5h | 2.4 |
| 2.6 | SSE 串流 Endpoint：`POST /api/chat/stream` | Api/Endpoints/ChatEndpoints.cs | 4h | 1.4, 2.1 |
| 2.7 | Session Endpoints：`/api/sessions` (CRUD, 個人) | Api/Endpoints/SessionEndpoints.cs | 2h | 2.3 |
| 2.8 | 記憶寫入（非同步）：Fact Extract → Embed → Qdrant Upsert | Api/Services/MemoryWriter.cs | 4h | 2.6 |

**里程碑**：
- `POST /api/chat/stream` → SSE 串流多輪對話
- Session 自動持久化，重啟後可恢復
- Context 超預算時自動壓縮
- `GET /api/sessions` → 列出個人歷史 Session

**依賴**：Phase 1

---

### Phase 3：Skill 引擎 + RAG（Week 6-8）⭐ MVP 關鍵

**目標**：Agent 可透過 Skill 呼叫外部工具，可從知識庫檢索上下文。

| # | 任務 | 產出 | 估時 | 依賴 |
|---|------|------|------|------|
| **Skill 引擎** | | | | |
| 3.1 | Skill YAML Schema 定義 + 驗證 | Core/Models/SkillDefinition.cs + schema.json | 3h | — |
| 3.2 | Skill Loader：YAML 載入 + 路徑遍歷防護 + Schema 驗證 | Api/Services/SkillLoader.cs | 4h | 3.1 |
| 3.3 | Skill Registry：註冊、發現、路由、熱更新（FileSystemWatcher） | Api/Services/SkillRegistry.cs | 5h | 3.2 |
| 3.4 | Tool Executor：工具呼叫執行器（API Call, File I/O, DB Query） | Api/Services/ToolExecutor.cs | 6h | 3.3 |
| 3.5 | MCP Client 整合：連接外部 MCP Tool Server | Api/Services/McpClient.cs | 5h | 3.4 |
| 3.6 | Agent Orchestrator：Intent Detection → Skill Routing → Tool Execution → Response | Api/Services/AgentOrchestrator.cs | 8h | 2.4, 3.3, 3.4 |
| 3.7 | 內建 Skill：elasticsearch-query（Infra 場景雛形） | Api/Skills/ElasticsearchQuerySkill.cs | 3h | 3.4 |
| **RAG** | | | | |
| 3.8 | Qdrant 整合：Collection 管理 + Upsert + Search | Api/Services/QdrantVectorStore.cs | 4h | — |
| 3.9 | Document Ingestion：文件上傳 → Chunk → Embed → Qdrant | Api/Services/DocumentIngestion.cs | 5h | 3.8 |
| 3.10 | RAG Pipeline：Query → Embed → Search → Rerank → Context Inject | Api/Services/RagPipeline.cs | 5h | 3.8, 2.4 |
| 3.11 | RAG Endpoints：`/api/rag/collections`, `/api/rag/ingest`, `/api/rag/search` | Api/Endpoints/RagEndpoints.cs | 3h | 3.9, 3.10 |
| 3.12 | Skill YAML 加入 RAG 配置（collections, max_results, min_similarity） | 更新 3.1 Schema | 2h | 3.1, 3.10 |
| **整合** | | | | |
| 3.13 | Agent Orchestrator + RAG 整合：Skill 可指定 RAG Collection | 更新 3.6 | 3h | 3.6, 3.10 |
| 3.14 | Skill Endpoints：`/api/skills` (list), `/api/skills/{id}` (detail) | Api/Endpoints/SkillEndpoints.cs | 2h | 3.3 |
| 3.15 | 撰寫 2-3 個範例 Skill YAML（Infra 報告、簡易查詢） | agents/*.yaml | 3h | 3.1 |

**里程碑**：
- Agent 可根據用戶意圖自動選擇 Skill → 呼叫工具 → 回傳結果
- 文件上傳後可被 RAG 檢索，注入對話上下文
- `GET /api/skills` → 列出所有已載入的 Skill
- Infra 報告 Skill 可查詢 Elasticsearch 並產出報告

**依賴**：Phase 2（Session + Context）

---

### Phase 4：User App（Week 9-10）

**目標**：用戶可透過 Web UI 進行對話、管理 Session、調整設定。

| # | 任務 | 產出 | 估時 | 依賴 |
|---|------|------|------|------|
| 4.1 | pnpm shared package：API Client SDK + SSE Handler + Types | web/packages/shared/ | 4h | 1.11 |
| 4.2 | pnpm shared package：UI 元件（ChatBubble, DataTable, Modal） | web/packages/shared/components/ | 4h | — |
| 4.3 | User App 骨架：Vite + React Router + Auth Context | web/packages/user-app/ | 3h | 4.1 |
| 4.4 | 登入/註冊頁面 | user-app/pages/LoginPage.tsx | 2h | 1.7, 4.3 |
| 4.5 | Chat 頁面：SSE 串流對話 + Markdown 渲染 + 程式碼高亮 | user-app/pages/ChatPage.tsx | 8h | 2.6, 4.1 |
| 4.6 | Agent 覆蓋層：思考過程、工具呼叫狀態、信心等級 | user-app/components/AgentOverlay.tsx | 4h | 3.6 |
| 4.7 | Session 歷史頁面：列表 + 搜尋 + 刪除 | user-app/pages/SessionsPage.tsx | 3h | 2.7 |
| 4.8 | 個人設定頁面：LLM 偏好、通知 | user-app/pages/SettingsPage.tsx | 3h | 1.5 |
| 4.9 | Dockerfile + nginx 配置 | user-app/Dockerfile + nginx.conf | 1h | — |

**里程碑**：
- 用戶可透過瀏覽器登入 → 對話 → 查看歷史 → 調整設定
- SSE 串流正常顯示，Agent 思考過程可視化

**依賴**：Phase 2（API Endpoints 就緒），可與 Phase 3 部分並行

> 💡 **並行策略**：Phase 3 的 Skill/RAG 後端開發期間，可先做 4.1-4.4（shared package + 登入），因為這些只依賴 Phase 1-2 的 API。

---

### Phase 5：Admin App（Week 11-12）

**目標**：管理員可管理用戶、LLM Provider、Skill、查看所有 Session 和 Log。

| # | 任務 | 產出 | 估時 | 依賴 |
|---|------|------|------|------|
| 5.1 | Admin App 骨架：Vite + React Router + Admin Layout | web/packages/admin-app/ | 2h | 4.1 |
| 5.2 | Dashboard 頁面：系統概覽（用量、健康、告警） | admin-app/pages/DashboardPage.tsx | 4h | — |
| 5.3 | 用戶管理頁面：列表 + 角色指派 + 停用 | admin-app/pages/UsersPage.tsx | 4h | 1.8 |
| 5.4 | LLM Provider 管理頁面：新增/刪除 Provider + 模型發現 | admin-app/pages/LlmProvidersPage.tsx | 5h | 1.5 |
| 5.5 | Skill/MCP 管理頁面：列表 + 啟用/停用 + YAML 編輯 | admin-app/pages/SkillsPage.tsx | 4h | 3.3 |
| 5.6 | Session 管理頁面：所有用戶 Session 查詢/刪除 | admin-app/pages/SessionsPage.tsx | 3h | 2.3 |
| 5.7 | Log 查看頁面：結構化日誌搜尋 + 時間範圍過濾 | admin-app/pages/LogsPage.tsx | 4h | — |
| 5.8 | Metrics 頁面：Token 用量 / 成本分析圖表 | admin-app/pages/MetricsPage.tsx | 3h | — |
| 5.9 | Dockerfile + nginx 配置 | admin-app/Dockerfile + nginx.conf | 1h | — |

**里程碑**：
- 管理員可登入 Admin App → 新增用戶 → 配置 LLM Provider → 管理 Skill
- 可查看所有用戶的 Session 和系統 Log

**依賴**：Phase 4（共用 shared package）

---

### Phase 6：護欄 + 收尾（Week 13-14）

**目標**：安全護欄上線、文件完善、部署指南就緒。

| # | 任務 | 產出 | 估時 | 依賴 |
|---|------|------|------|------|
| 6.1 | Input Guardrails：Prompt Injection + Jailbreak 偵測 | Api/Middleware/InputGuardrails.cs | 5h | — |
| 6.2 | Output Guardrails：PII Redaction + Toxicity Filter | Api/Middleware/OutputGuardrails.cs | 4h | — |
| 6.3 | Rate Limiting：per-user + per-endpoint | Api/Middleware/RateLimitMiddleware.cs | 2h | 1.8 |
| 6.4 | 全域錯誤處理 + 結構化 Log | Api/Middleware/ErrorHandlingMiddleware.cs | 3h | — |
| 6.5 | OpenTelemetry 整合：Traces + Metrics | Program.cs + Middleware | 3h | — |
| 6.6 | 整合測試：核心流程 E2E 測試 | tests/Integration/ | 6h | P1-P5 |
| 6.7 | 部署指南文件：客戶 IT 團隊的安裝/配置/維護手冊 | docs/DEPLOYMENT.md | 4h | — |
| 6.8 | API 文件：OpenAPI/Swagger 自動產生 | Program.cs + Swagger | 2h | — |
| 6.9 | compose.yml 生產配置：含 nginx SSL、環境變數模板 | compose.prod.yml | 3h | — |

**里程碑**：
- 所有護欄生效，通過基本安全測試
- `podman compose -f compose.prod.yml up` → 完整系統啟動
- 客戶 IT 團隊可照 DEPLOYMENT.md 獨立部署

**依賴**：Phase 3-5 基本完成

---

## 三、Phase 依賴圖

```
P0: 骨架 ──────────────────────────────────────────────────┐
  │                                                         │
  ▼                                                         │
P1: 核心基礎 ──────────────────────────────────────────────┐│
  │                                                       ││
  ▼                                                       ││
P2: Session + Context ────────────────────────────────────┐││
  │                                                      │││
  ├──────────────────┐                                   │││
  ▼                  ▼                                   │││
P3: Skill + RAG   P4: User App (4.1-4.4 可並行)          │││
  │                  │                                   │││
  │                  ▼                                   │││
  │              P4: User App (4.5-4.9)                  │││
  │                  │                                   │││
  ▼                  ▼                                   │││
P5: Admin App ────────────────────────────────────────────┘││
  │                                                        ││
  ▼                                                        ││
P6: 護欄 + 收尾 ◄──────────────────────────────────────────┘│
                                                            │
                                                            │
  Phase 7-8 (Post-MVP, 見下方)                              │
```

### 可並行的工作（1 人上下文切換）

| 主要工作 | 可穿插的工作 | 原因 |
|----------|-------------|------|
| P1: 後端核心 | 撰寫 compose.yml、CI 配置 | 獨立於後端邏輯 |
| P2: Session | shared package (4.1-4.2) | 只依賴 API 介面定義 |
| P3: Skill 引擎 | 登入頁面 (4.4)、Chat UI 骨架 (4.3) | 只依賴 Auth API |
| P5: Admin App | 整合測試 (6.6)、部署文件 (6.7) | 獨立工作 |

---

## 四、Post-MVP 路線圖

### Phase 7：Desktop App（v0.2.0，+3-4 週）

| # | 任務 | 估時 |
|---|------|------|
| 7.1 | Avalonia 專案骨架 + MVVM 結構 | 4h |
| 7.2 | API Client SDK（C# 版，共用 Core Models） | 4h |
| 7.3 | Chat View + SSE 串流 | 8h |
| 7.4 | Session 歷史 + 設定 | 4h |
| 7.5 | 本機快取（SQLite） | 3h |
| 7.6 | 跨平台打包（Win/Mac/Linux） | 4h |

### Phase 8：場景落地（v0.3.0，每個場景 +2-4 週）

| 場景 | 核心工作 | 估時 |
|------|----------|------|
| **Infra 監控** | ELK Skill + Grafana Skill + 報告模板 + Runbook RAG | 2-3 週 |
| **市場交易** | 市場數據 Skill + 指標引擎 + 回測 Skill + 策略 RAG | 3-4 週 |
| **製程分析** | 數據收集 Skill + 模擬器 Skill + 統計分析 + 製程 RAG | 3-4 週 |

### Phase 9：進階功能（v0.4.0+）

| 功能 | 說明 |
|------|------|
| Prompt Registry | 版本管理 + A/B 測試 + 自動回滾 |
| 多 Agent 協作 | MAF Graph Workflow、Agent 間委派 |
| SSO 整合 | Entra ID / LDAP / SAML |
| 行動端 | React Native 或 PWA |
| 多租戶 | Tenant 隔離、資源配額 |

---

## 五、風險與緩解

| 風險 | 機率 | 影響 | 緩解策略 |
|------|------|------|----------|
| MAF 1.0 文件不足或 Bug | 中 | 高 | 底層用 SK，MAF 僅上層編排；遇到問題退回 SK |
| 1 人開發進度延遲 | 高 | 中 | MVP 範圍已最小化；可砍 P5 Admin App 延後 |
| MCP 生態不成熟 | 中 | 中 | Skill 引擎不依賴 MCP，MCP 是加分項 |
| 客戶環境差異大 | 中 | 中 | compose.yml 抽象化 + 詳細 DEPLOYMENT.md |
| LLM API 成本超支 | 低 | 中 | 模型分層（規劃用強模型、執行用弱模型）+ 本地 Ollama |

---

## 六、MVP 交付檢查清單

### 功能檢查

- [ ] 用戶可註冊/登入（JWT）
- [ ] 用戶可進行多輪 SSE 串流對話
- [ ] 用戶可切換 LLM Provider 和模型
- [ ] Session 持久化，重啟後可恢復歷史
- [ ] Agent 可根據意圖自動選擇 Skill
- [ ] Skill 可呼叫外部工具（API、File I/O）
- [ ] 文件上傳後可被 RAG 檢索
- [ ] RAG 結果注入對話上下文
- [ ] 管理員可管理用戶和角色
- [ ] 管理員可新增/刪除 LLM Provider
- [ ] 管理員可管理全域 Skill
- [ ] 管理員可查看所有用戶 Session
- [ ] 管理員可查看系統 Log

### 技術檢查

- [ ] `podman compose up` 一鍵啟動
- [ ] 所有 API 有 Swagger 文件
- [ ] 核心流程有整合測試
- [ ] DB Provider 可透過 Config 切換（至少 PostgreSQL + SQLite）
- [ ] LLM Provider 可透過 Config + UI 動態新增
- [ ] SSE 串流穿透企業代理（無 WebSocket 依賴）
- [ ] 所有依賴為 OSI 認可開源授權

### 文件檢查

- [ ] DEPLOYMENT.md（客戶 IT 團隊部署指南）
- [ ] API.md（API 端點文件）
- [ ] SKILL_AUTHORING.md（Skill YAML 撰寫指南）
- [ ] README.md（專案總覽）

---

## 七、開發環境需求

| 工具 | 版本 | 用途 |
|------|------|------|
| .NET SDK | 10.x | 後端開發 |
| Node.js | 20 LTS | 前端開發 |
| pnpm | 9.x | Monorepo 管理 |
| Podman / Docker | 5.x / 27.x | 容器編排 |
| Rider 或 VS Code | Latest | IDE |
| Git | Latest | 版本控制 |

### 本機最低需求

| 資源 | 最低 | 建議 |
|------|------|------|
| RAM | 16 GB | 32 GB（跑 Ollama + Qdrant） |
| CPU | 4 cores | 8 cores |
| Disk | 20 GB | 50 GB（模型檔案） |
| GPU | 無（用 API） | NVIDIA 6GB+ VRAM（本地 Ollama） |

---

*規劃日期：2026-06-07*
*預估 MVP：14-16 週（1 人開發）*
