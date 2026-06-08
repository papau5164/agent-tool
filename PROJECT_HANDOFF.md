# Agent Template Tool - 專案交接文件

## 當前狀態

**Phase**: Phase 4 完成  
**日期**: 2026-06-08  
**版本**: 0.5.0-user-app

## 已完成的工作

### Phase 0: 專案骨架 ✅

- [x] 建立 .NET Solution (Core + Api + Desktop)
- [x] 建立 pnpm monorepo (shared + user-app + admin-app)
- [x] 撰寫 compose.yml (API + PostgreSQL + Valkey + Qdrant + Ollama + nginx ×2)
- [x] 配置 CI (GitHub Actions)
- [x] 建立 AGENT.md + PROJECT_HANDOFF.md

### Phase 1: 核心基礎 ✅

- [x] AgentTool.Core Models (LlmMessage, SessionState, TokenUsage, User, LlmProvider)
- [x] Configuration POCOs (ChatMemorySettings, LlmProviderSettings, DatabaseSettings, JwtSettings, ValkeySettings, QdrantSettings)
- [x] 移植 TokenEstimator.cs
- [x] IChatClient Pipeline (ChatClientFactory + LlmProviderService)
- [x] LLM Provider 動態發現 (IModelDiscoveryProvider + OpenAI/Ollama 實作 + ModelDiscoveryService)
- [x] 自訂 LLM 適配器介面 (ICustomLlmAdapter + CustomLlmAdapterChatClient)
- [x] JWT 認證 (JwtTokenService + PasswordHasher + AuthService)
- [x] RBAC Middleware (RbacMiddleware + RequireRoleAttribute + RoleAuthorizationHandler)
- [x] DB 抽象層 (AppDbContext + DatabaseConfigurationExtensions + DesignTimeDbContextFactory)
- [x] DB Migration (InitialCreate - Users, Sessions, Messages, LlmProviders, RefreshTokens)
- [x] API Endpoints (/api/auth/*, /api/models/*, /api/health/*)
- [x] ErrorHandlingMiddleware + RateLimitMiddleware
- [x] Program.cs 服務註冊與中介軟體配置
- [x] appsettings.json 完整配置

### Phase 2: Session + Context ✅

- [x] Session Manager (狀態機 + CRUD 操作)
- [x] Valkey 整合 (Session 熱層快取 + TTL 管理)
- [x] Context Assembly Engine (Token Budget + KV Cache 佈局 + 多策略壓縮)
- [x] Compaction Pipeline (SlidingWindow + TokenTruncation + Hybrid 策略)
- [x] SSE 串流 Endpoint (/api/chat/stream + /api/chat)
- [x] 記憶寫入服務 (MemoryWriter + Qdrant 整合)

### Phase 3: Skill 引擎 + RAG ✅

- [x] Skill YAML Schema 定義 (SkillDefinition + 驗證模型)
- [x] Skill Loader (YAML 解析 + 檔案載入)
- [x] Skill Registry (動態註冊 + 熱更新 + 意圖匹配)
- [x] Tool Executor (API Call + File I/O + DB Query + MCP)
- [x] MCP Client (JSON-RPC 2.0 + tools/list + tools/call)
- [x] Agent Orchestrator (Intent → Skill → Tool → Response)
- [x] Document Ingestion Service (文件分塊 + Embedding + Qdrant 上傳)
- [x] RAG Pipeline (Query Embedding + Qdrant Search + Context Injection)
- [x] Skill Endpoints (/api/skills/* - CRUD + 重載)
- [x] RAG Endpoints (/api/rag/* - Collection 管理 + 文件上傳 + 檢索)
- [x] 範例 Skills (infra-report.yaml + code-review.yaml)
- [x] appsettings.json Skills 配置

### 文件 ✅

- [x] ANALYSIS.md - 完整分析報告
- [x] ARCHITECTURE.md - 系統架構設計
- [x] STACK_DECISION.md - 技術棧決策矩陣
- [x] SCENARIOS.md - 三大場景詳細設計
- [x] REUSE_MAP.md - 既有 AI_Tool 可複用元件對照
- [x] OPEN_SOURCE_AUDIT.md - 開源授權審計
- [x] PLAN.md - 實作規劃

## 下一步工作

### Phase 4: User App (React + TypeScript + Vite) ✅

**目標**: 建立用戶端 Web UI，提供對話、Session 管理、設定等功能

**已完成**:
- [x] pnpm monorepo 結構設定
- [x] Shared package - API Client + Types
- [x] Shared package - Auth Context + Hooks (useAuth, useChat, useSessions)
- [x] Shared package - SSE Handler (fetchSSE)
- [x] User App - Login/Register 頁面
- [x] User App - Chat 頁面 (SSE 串流對話)
- [x] User App - Sessions 歷史頁面
- [x] User App - Settings 頁面
- [x] User App - Routing + Protected Routes
- [x] Navigation 元件
- [x] Vite 配置 + Build 驗證 (249KB gzip:78KB)

**技術棧**: React 19 + TypeScript + Vite 6 + React Router DOM 7 + pnpm workspace

**啟動方式**:
```bash
cd web/packages/user-app
pnpm dev          # 開發模式 (http://localhost:5173)
pnpm build        # 生產構建
```

## 下一步工作

### Phase 5: Admin App (預估 2 週)

**目標**: 管理員可管理用戶、LLM Provider、Skill、查看所有 Session 和 Log

#### 關鍵任務

1. Admin App 骨架 (Vite + React Router + Admin Layout)
2. Dashboard 頁面 (系統概覽：用量、健康、告警)
3. 用戶管理頁面 (列表 + 角色指派 + 停用)
4. LLM Provider 管理頁面 (新增/刪除 Provider + 模型發現)
5. Skill/MCP 管理頁面 (列表 + 啟用/停用 + YAML 編輯)
6. Session 管理頁面 (所有用戶 Session 查詢/刪除)
7. Log 查看頁面 (結構化日誌搜尋 + 時間範圍過濾)
8. Metrics 頁面 (Token 用量 / 成本分析圖表)
9. Dockerfile + nginx 配置

#### 里程碑

- 管理員可登入 Admin App → 新增用戶 → 配置 LLM Provider → 管理 Skill
- 可查看所有用戶的 Session 和系統 Log

### Phase 6: 護欄 + 收尾 (預估 2 週)

**目標**: 安全護欄上線、文件完善、部署指南就緒

#### 關鍵任務

1. Input Guardrails (Prompt Injection + Jailbreak 偵測)
2. Output Guardrails (PII Redaction + Toxicity Filter)
3. Rate Limiting (per-user + per-endpoint)
4. 全域錯誤處理 + 結構化 Log
5. OpenTelemetry 整合 (Traces + Metrics)
6. 整合測試 (核心流程 E2E 測試)
7. 部署指南文件 (客戶 IT 團隊的安裝/配置/維護手冊)
8. API 文件 (OpenAPI/Swagger 自動產生)
9. compose.yml 生產配置 (含 nginx SSL、環境變數模板)

#### 里程碑

- 所有護欄生效，通過基本安全測試
- `podman compose -f compose.prod.yml up` → 完整系統啟動
- 客戶 IT 團隊可照 DEPLOYMENT.md 獨立部署

## 已知問題

### LSP 錯誤 (非本專案)

以下 LSP 錯誤來自其他專案 (AI_Tool_ASPDOTNET)，不影響本專案：

- `AI_Tool_ASPDOTNET_0.0.3.1/src/AI_Tool_Agent.Web/appsettings.json` - JSON 格式錯誤
- `AI_Tool_ASPDOTNET_0.0.3.1/src/AI_Tool_Agent.Web/wwwroot/app.js` - forEach callback 錯誤

這些是既有專案的問題，可在未來重構時修復。

## 技術決策記錄

### 為什麼選擇 React 而非 Blazor?

1. **部署極簡**: 靜態檔案 + nginx (~25MB)
2. **SSE 原生支援**: EventSource API，無 WebSocket 依賴
3. **人才最廣**: 44.7% 開發者使用 (vs Blazor 7%)
4. **生態系最豐**: assistant-ui, shadcn/ui, Recharts 等
5. **客戶 IT 易維護**: 不同客戶的 IT 團隊容易找到 React 開發者

### 為什麼選擇 Valkey 而非 Redis?

1. **授權**: Valkey 是 BSD-3 (寬鬆)，Redis 8 是 AGPLv3 (copyleft)
2. **商業安全**: 部署於客戶環境無 copyleft 義務
3. **治理**: Linux Foundation 治理，AWS/Google/Oracle 支持
4. **相容性**: Redis 7.2 API 完全相容，零遷移成本

### 為什麼選擇 Podman 而非 Docker?

1. **Rootless 預設**: 企業 IT 常限制 root daemon
2. **無授權成本**: Docker Desktop 對 250+ 員工收費
3. **RHEL 預裝**: Red Hat 2019 年從 RHEL 8+ 移除 Docker
4. **Quadlet + systemd**: 容器像標準 Linux 服務

### 為什麼雙 UI (User App + Admin App)?

1. **職責分離**: 用戶 UI 純淨，無管理功能干擾
2. **安全隔離**: Admin 可放內網 / 不同 port / 不同域名
3. **共用程式碼**: pnpm monorepo 的 shared package 避免重複
4. **獨立部署**: 可分別更新，不影響對方

## 開發環境快速啟動

```bash
# 1. 複製專案
git clone <repo-url>
cd agent_tool

# 2. 啟動基礎設施
podman compose up -d postgres valkey qdrant ollama

# 3. 啟動後端
cd src/AgentTool.Api
dotnet run

# 4. 啟動前端 (新終端)
cd web
pnpm install
pnpm dev

# 5. 開啟瀏覽器
# User App: http://localhost:5173
# Admin App: http://localhost:5174
```

## 聯繫資訊

- **專案負責人**: [待填寫]
- **主要開發者**: [待填寫]
- **開始日期**: 2026-06-07
- **預計 MVP**: 14-16 週 (1 人開發)

## 附錄

### 相關文件路徑

- 專案根目錄: `Z:\AI\opencode\projects\agent_tool\`
- 文件目錄: `Z:\AI\opencode\projects\agent_tool\docs\`
- 既有 AI_Tool 專案: `Z:\AI\opencode\projects\AI_Tool_ASPDOTNET\`

### 重要參考

- [Microsoft Agent Framework 文件](https://learn.microsoft.com/en-us/agent-framework/)
- [React 19 文件](https://react.dev/)
- [Avalonia 文件](https://docs.avaloniaui.net/)
- [Qdrant 文件](https://qdrant.tech/documentation/)
- [Valkey 文件](https://valkey.io/)

---

**最後更新**: 2026-06-08  
**下次更新**: Phase 5 完成後
