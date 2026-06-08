# Agent Template Tool — 完整分析報告

> 基於 4 路並行研究（LLM Agent 架構模式、C#/.NET 生態評估、既有 AI_Tool 探查、Agent 記憶架構）的綜合分析。
> 研究日期：2026-06-07

---

## 一、執行摘要

### 核心結論

1. **C#/.NET 在 2026 年是 Agent 開發的戰略優勢選擇** — Microsoft Agent Framework 1.0（2026 年 4 月 GA/LTS）統一了 Semantic Kernel 與 AutoGen，C# 是首要語言。
2. **既有 AI_Tool_ASPDOTNET 0.0.3.1 提供了可複用的核心模式** — Token 估算、多 Provider LLM 串接、YAML Agent 定義、Token-Based Compaction 皆可直接移植。
3. **三大場景皆可基於同一套 Agent Runtime + 不同 Skill 組合實現** — 核心引擎統一，場景差異化透過 Skill/RAG/Tool 配置完成。
4. **記憶系統是最複雜的子系統** — 需要分層壓縮、Session 狀態機、Context Budget 管理、向量檢索四個維度協同工作。

### 風險評估

| 風險 | 等級 | 緩解策略 |
|------|------|----------|
| MAF 1.0 剛發布（2026-04），社群經驗有限 | 中 | 底層 SK + DI 已成熟，MAF 只是上層封装 |
| C# Agent 教學/範例比 Python 少 | 低 | 官方文件 C#-first，且架構模式跨語言通用 |
| Avalonia WASM 仍在 Preview | 低 | Desktop 用 Avalonia，Web 用 React，各自獨立 |
| 三大場景領域知識差異大 | 高 | 每個場景需獨立的 Domain Expert 參與 Skill 定義 |

---

## 二、LLM Agent 框架生態（2026）

### 框架比較矩陣

| 框架 | 核心架構 | Token 開銷/呼叫 | 學習曲線 | 最佳用途 | C# 支援 |
|------|----------|----------------|----------|----------|---------|
| **Microsoft Agent Framework 1.0** | Kernel + Plugin + Graph Workflow | 400-700 | 中 (30-45h) | 企業 .NET/Azure | ✅ **首要語言** |
| **LangGraph** | 狀態化 DAG/循環圖 | 500-900 | 陡 (40-60h) | 複雜 Pipeline | ❌ Python only |
| **CrewAI** | 角色團隊（序列/階層/共識） | 350-600 | 中 (15-25h) | 多 Agent 協作 | ❌ Python only |
| **AutoGen (AG2)** | 對話式群組聊天 | 800-1500 | 陡 (60-80h) | 研究/實驗 | ✅ 已併入 MAF |
| **Vercel AI SDK** | 輕量串流層 | 120-200 | 低 (8-15h) | Web Chatbot | ❌ JS/TS only |

### 關鍵決策：為什麼選 Microsoft Agent Framework

1. **C# 首要語言** — 與團隊 C# > JS > Py 優先序完全吻合
2. **統一抽象層** — `Microsoft.Extensions.AI` 的 `IChatClient` 讓 Provider 切換是一行 DI 變更
3. **Graph Workflow** — 內建序列/並行/Handoff/群聊多 Agent 編排
4. **MCP 原生支援** — 工具定義與執行分離，跨框架共享 Tool Server
5. **LTS 承諾** — Microsoft 多年投資路線圖
6. **企業級基礎** — DI、OpenTelemetry、AOT、Circuit Breaker 全部內建

### 框架開銷對成本的影響

> TokenMix 研究：框架影響總 AI 費用的 15-35%，而模型品質變動僅 5-10%。
> **選擇低開銷框架 + 正確模型分層（規劃用強模型、執行用弱模型）比選最便宜的模型更重要。**

---

## 三、C#/.NET 生態成熟度評估

### 生態全景

```
Microsoft Agent Framework 1.0 (GA/LTS)
├── Microsoft.Extensions.AI (IChatClient 統一抽象)
│   ├── ~100 NuGet Provider 套件
│   ├── OpenAI / Azure OpenAI / Anthropic / Google Gemini / Ollama
│   └── 中介軟體 Pipeline (Cache → Telemetry → FunctionInvocation)
├── Microsoft.Extensions.VectorData (向量資料庫統一抽象)
│   ├── Qdrant / Pinecone / Weaviate / Milvus / Azure AI Search
│   ├── SQL Server 2025 (原生 VECTOR + DiskANN)
│   └── PostgreSQL (pgvector) / Redis / SQLite / InMemory
├── MCP Client (工具協定)
├── Graph Workflow (多 Agent 編排)
└── 內建 Compaction Pipeline (記憶壓縮)
```

### 官方 LLM Provider SDK

| Provider | NuGet 套件 | 官方支援 | IChatClient |
|----------|-----------|----------|-------------|
| OpenAI | `OpenAI` (v2.10) | ✅ Microsoft + OpenAI 共同開發 | ✅ |
| Azure OpenAI | `Azure.AI.OpenAI` | ✅ Microsoft | ✅ |
| Anthropic Claude | `Anthropic` (v10+) | ✅ Anthropic 官方 | ✅ |
| Google Gemini | `Google.GenAI` (v1.6.1) | ✅ Google 官方 | ✅ |
| Ollama (本地) | `OllamaSharp` | ✅ 社群廣泛使用 | ✅ |
| AWS Bedrock | `Anthropic.Bedrock` | ✅ 透過 Anthropic SDK | ✅ |

### 跨平台 UI 評估

| 框架 | Win | Mac | Linux | WASM | 渲染 | 結論 |
|------|-----|-----|-------|------|------|------|
| **.NET MAUI** | ✅ | ✅ Mac Catalyst | ❌ | ❌ | 原生控制項 | ⚠️ 行動優先，無 Linux |
| **Avalonia 11.3** | ✅ | ✅ Native Cocoa | ✅ **一等公民** | ⚠️ Preview | Skia 自繪 | ✅ **桌面優先** |
| **Uno Platform 6** | ✅ | ✅ | ✅ | ✅ | 混合 | ✅ 最廣覆蓋 |

**決策：Avalonia 11.3** — 唯一成熟的 .NET 選項同時支援 Linux，效能比 MAUI 快 3-6 倍，記憶體用量減半。

### 生產環境案例

| 組織 | 技術棧 | 規模 |
|------|--------|------|
| Levi Strauss & Co. | Microsoft Foundry + Agent Framework | 企業級 Super Agent |
| Industrial Rental Ops Agent | .NET 10 + Anthropic + EF Core | Docker, 131 自動測試 |
| Enterprise Multi-Agent System | .NET 8 + Azure OpenAI + MCP | 7 層架構, Entra ID |
| AG-UI DevOps Command Center | .NET + Blazor + MAF | 事件指揮中心 |

---

## 四、記憶存取架構深度分析

### 4.1 三層記憶模型（生產標準）

| 層級 | 儲存 | 存續期 | 實現模式 |
|------|------|--------|----------|
| **工作記憶** (短期) | Context Window 內 | 僅 Session | 滑動窗口、摘要、選擇性提取 |
| **情節記憶** | 向量 DB / 結構化表 | 跨 Session | 決策日誌、時間戳事件、用戶設定 |
| **程序記憶** | System Prompt / 微調 | 永久 | 成功模式、啟發式、領域規則 |

### 4.2 分層壓縮 Pipeline

```
訊息歷史
├── Tier 1: 保護區（永遠原文）
│   • 最近 N 對訊息（自適應：下限 3 對，上限可用預算）
│   • 「釘選」訊息（系統指令、關鍵約束）
│
├── Tier 2: 可壓縮區（摘要化）
│   • 保護窗口外的訊息
│   • 分組後提交 LLM 摘要
│
└── Tier 3: 歸檔區（驅逐至長期儲存）
    • 超出 Session 保留窗口
    • 可透過 RAG/向量檢索取回
```

### 4.3 壓縮策略比較

| 策略 | 激進度 | 上下文保留 | 需要 LLM | 適用場景 |
|------|--------|-----------|----------|----------|
| **ToolResultCollapse** | 低 | 高 — 折疊工具呼叫/結果對 | 否 | 回收冗長工具輸出空間 |
| **Summarization** | 中 | 中 — 以摘要取代歷史 | 是 | 長對話需保留脈絡 |
| **SlidingWindow** | 高 | 低 — 丟棄最舊輪次 | 否 | 硬性輪次限制 |
| **Truncation** | 高 | 低 — 丟棄最舊群組 | 否 | 緊急 Token 預算後備 |
| **EntityExtraction** | 中 | 高 — 保留實體+關係 | 是 | 事實密集型對話 |

**MAF 內建 Pipeline 組合**（由溫和到激進）：
```
ToolResultCollapse → Summarization → SlidingWindow → Truncation
```

### 4.4 Session 管理：資源模型

Session 是**伺服器端資源**，有身份、生命週期、操作 — 不是作為 payload 傳遞的聊天陣列。

```
POST   /sessions                    → 建立新 Session
GET    /sessions/{id}               → 取得元資料 + 狀態
POST   /sessions/{id}/messages      → 附加訊息
POST   /sessions/{id}/runs          → 觸發模型輪次
POST   /sessions/{id}/fork?at={msg} → 從檢查點分支
POST   /sessions/{id}/checkpoint    → 命名檢查點
GET    /sessions/{id}/export        → 可攜式 JSON 匯出
```

### 4.5 Session 狀態機

```
         ┌──────────┐
         │   IDLE   │
         └────┬─────┘
              │ 用戶訊息
              ▼
         ┌──────────┐
    ┌────│ RUNNING  │◄──── 工具結果
    │    └────┬─────┘
    │         │
    ▼         ▼
┌────────┐ ┌──────────┐
│WAITING │ │COMPLETED │
│FOR_TOOL│ └──────────┘
└────────┘
    │
    ▼
┌──────────────┐
│REQUIRE_HUMAN │
│_APPROVAL     │
└──────────────┘
```

### 4.6 Context Window 最佳化

**Persistent Substrate → Ephemeral Projection 模式**：

```
持久基底 (磁碟/向量 DB/Redis)
├── 長期記憶（事實、偏好、過去決策）
├── Session 歷史（工具呼叫、觀察、摘要）
├── 知識庫（文件、程式碼、參考資料）
├── 系統配置（指令、角色、工具）
└── 工作狀態（當前任務、中間結果）

         ↓ Context Assembly Engine ↓

短暫投影 (Context Window, ~8k-128k tokens)
├── System Prompt（固定角色 + 任務相關指令）
├── 相關知識（檢索取得，非批次傾倒）
├── 近期歷史（最近 N 輪或已摘要）
└── 當前觀察（最近工具結果 / 用戶訊息）
```

**KV Cache 佈局規則**：穩定內容在前（System Prompt），動態內容在後。任何早期區塊的變更都會使所有後續 KV Cache 失效。

### 4.7 向量資料庫選擇（C#/.NET）

| 向量 DB | NuGet | .NET 支援 | 生產就緒 | 推薦場景 |
|---------|-------|-----------|----------|----------|
| **Qdrant** | `Qdrant.Client` (1.17) | ✅ 完整 gRPC + DI | ✅ | **自架首選** |
| **Azure AI Search** | `Azure.Search.Documents` | ✅ 一等公民 | ✅ | Azure 用戶 |
| **SQL Server 2025** | 原生 T-SQL (DiskANN) | ✅ 內建 | ✅ | 已有 SQL Server 的企業 |
| **pgvector** | `Npgsql` | ✅ 透過 EF Core | ✅ | PostgreSQL 用戶 |
| **Weaviate** | `Weaviate.Client` (1.1.1) | ✅ LINQ ORM | ✅ | 需 ORM 體驗 |
| **Milvus** | `Milvus.Client` (2.2.2-preview) | ⚠️ Preview | ⚠️ | 大規模分散式 |

**SQL Server 2025 的戰略意義**：原生 `VECTOR` 欄位 + DiskANN 索引 = 交易資料庫和向量資料庫是同一個。無需額外基礎設施。

---

## 五、Skill 系統設計

### 5.1 MCP（Model Context Protocol）

Anthropic 的開放標準，已成為 2026 年可攜式工具目錄的事實標準。

```
Skill Registry
├── Skill Definition (YAML + JSON Schema)
│   ├── Metadata (name, description, version)
│   ├── Dependencies (required tools, models)
│   └── Invocation Interface (input/output schema)
├── Dynamic Loader (runtime hot-reload)
├── Router (intent → skill matching)
└── Observability (call traces, latency, success rate)
```

### 5.2 工具定義生產要求

1. **所有工具必須有 JSON Schema** — 型別化引數大幅減少格式錯誤的工具呼叫
2. **工具應為冪等的** — 相同輸入 = 相同輸出，支援快取、重試、確定性測試
3. **工具回傳結構化錯誤** — Agent 可從中恢復，而非原始堆疊追蹤
4. **按需熱載入** — 監控 Skill 目錄變更，無需重啟 Agent 即註冊新功能

---

## 六、限制 Harness（Guardrails）

### 四層防禦架構

```
用戶 → [輸入護欄] → [LLM] → [輸出護欄] → [行為護欄] → 用戶
          ↓                                      ↓
   Prompt Injection 偵測                    PII 編輯
   Jailbreak 偵測                          毒性過濾
   輸入消毒                                幻覺檢查
                                          合規審計
```

### 護欄工具比較

| 工具 | 類別 | 覆蓋範圍 | 延遲 | 授權 |
|------|------|----------|------|------|
| **LLM Guard** (Protect AI) | 輸入+輸出掃描器 | PII、毒性、注入、機密 | 掃描器依賴 | MIT |
| **NeMo Guardrails** (NVIDIA) | 對話流控制 | 主題、事實、越獄 (Colang DSL) | 規則依賴 | Apache 2.0 |
| **Guardrails AI** | 輸出驗證 | 驗證器 Hub | 驗證器依賴 | Apache 2.0 |
| **Lakera Guard** | 輸入安全 (託管) | 注入、越獄、PII | 亞秒分類器 | 商用 |

**生產教訓**：在 API 邊界觸發護欄 — 同步 Policy Check，而非事後儀表板。

---

## 七、多平台 UI 架構

### 推薦模式：API + 宣告式 UI 協定

```
[Web Client (React + Vite)]    ↘
[Desktop (Avalonia)]    →  [統一 API Gateway] → [Agent Runtime]
[Mobile (future)]            ↗
                        ↓
              [SSE / WebSocket]
         (串流 Agent 思考/動作)
```

### Agent UI 設計模式

1. **共享畫布** — Agent 可視化呈現工作內容（流程圖、數據圖、系統圖）
2. **Agent 覆蓋層** — 非侵入式「意圖覆蓋」顯示思考過程、信心等級、需要的決策
3. **即時狀態同步** — WebSocket 處理 Agent 間 + 人-Agent 同步
4. **人機協作模式**：
   - **HITL（參與型）**：高風險決策需人工批准 → 交易 Agent
   - **HOTL（監督型）**：Agent 持續運行，人工監控儀表板 → Infra Agent
   - **委派型**：設定目標，Agent 自主執行 → 製程 Agent

---

## 八、既有 AI_Tool_ASPDOTNET 可複用分析

### 版本演進

```
v0.0.2.0 ── 單體（單專案）
     ↓
v0.0.3.0 ── 模組化（4 專案：Abstractions/Core/Web RCL/MAP.Web）
     ↓         問題：80% Core 程式碼未被使用
     ↓
v0.0.3.1 ── 簡化（2 專案：Core + Web）★ 工作版本
     ↓         AgentSkillService.cs = 1415 行（真正的編排器）
     ↓
v0.0.4.0 ── 嵌入式 Widget（RCL NuGet 套件）★ 未來方向
```

### 可直接複用元件

| 元件 | 路徑 | 理由 |
|------|------|------|
| **TokenEstimator.cs** | Core/Services/ | 純邏輯、CJK 感知、零依賴 |
| **LlmModels.cs** | Core/Models/ | 核心模型（LlmMessage, TokenUsage 等）|
| **ChatMemorySettings.cs** | Core/Configuration/ | Settings POCO 模式 |
| **appsettings.json 結構** | Web/ | Provider/Agent/Tool 配置 Schema |
| **Agent YAML 格式** | agents/*/agent.yaml | decisionPrompt + summaryPrompt |
| **LlmService 模式** | Web/Services/ | 多 Provider 抽象，乾淨且已測試 |
| **AgentLoaderService** | Web/Services/ | YAML 載入 + 路徑遍歷防護 |

### 需重新設計的部分

| 元件 | 問題 | 新設計方向 |
|------|------|-----------|
| **AgentSkillService.cs** | 1415 行單檔，職責過多 | 拆分為 AgentOrchestrator + ToolExecutor + ContextManager |
| **無單元測試** | 零測試覆蓋 | 新專案從第一天加入測試 |
| **Controller 風格** | 傳統 Controller | 改用 Minimal API |
| **無向量檢索** | 無 RAG 能力 | 加入 Qdrant + SK VectorStore |
| **無 Session 持久化** | 僅前端 localStorage | 後端 Valkey + RDBMS 雙層 |

---

## 九、技術棧最終決策（v2 — 開源優先）

| 層級 | 選擇 | 授權 | 理由 |
|------|------|------|------|
| **Agent SDK** | Microsoft Agent Framework 1.0 | MIT | GA/LTS、多 Provider、Graph Workflow |
| **LLM 客戶端** | `Microsoft.Extensions.AI` + 自訂適配器 | MIT | IChatClient 抽象、支援所有 Provider + 自訂 API |
| **RDBMS** | PostgreSQL ✅ / SQL Server / MySQL / Oracle / SQLite | 多種 | Config 驅動切換，EF Core 抽象層 |
| **向量儲存** | Qdrant（自架）/ pgvector / 內建 | Apache 2.0 | 依 DB Provider 選擇向量策略 |
| **RAG** | MAF 內建 + VectorRAG.Net（桌面離線） | MIT | 生產 Pipeline + 亞毫秒嵌入式選項 |
| **Embedding** | 依 Provider 配置 | — | 統一 IEmbeddingGenerator 抽象 |
| **桌面 UI** | Avalonia 11.3 | MIT | 唯一成熟 .NET 選項支援 Linux |
| **Web UI** | **React 19 + TypeScript + Vite（雙 App）** | MIT | User App (:80) + Admin App (:8080)，pnpm monorepo 共用 |
| **後端** | ASP.NET Core Minimal API | MIT | 同級最佳 HTTP 框架 |
| **遙測** | OpenTelemetry → Grafana | Apache 2.0 | 原生、零自訂程式碼 |
| **快取** | **Valkey**（熱層）+ `UseDistributedCache()` | BSD-3 | Redis 開源替代，API 完全相容 |
| **韌性** | Polly via `Microsoft.Extensions.Http.Resilience` | MIT | Circuit Breaker、Retry、Bulkhead |
| **護欄** | NeMo Guardrails + LLM Guard | Apache 2.0 + MIT | Colang DSL + 掃描器 |
| **Auth / RBAC** | JWT + 角色分級 (5 級) | MIT | User/PowerUser/Admin/SkillDev/DevOps |

> ⚠️ 所有生產依賴均為 OSI 認可開源授權。詳見 `OPEN_SOURCE_AUDIT.md`。

---

## 十、下一步行動

### Phase 1：基礎骨架（2-3 週）
- [ ] 建立 Solution 結構（Core + API + React Web + Avalonia Desktop）
- [ ] 移植 TokenEstimator + LlmModels + ChatMemorySettings
- [ ] 實作 IChatClient Pipeline（多 Provider + 自訂適配器介面）
- [ ] 實作 DB 抽象層（EF Core + Config 驅動 Provider 切換）
- [ ] 實作 Session Manager（狀態機 + Valkey + RDBMS）
- [ ] 實作 Context Assembly Engine（Token Budget + KV Cache 佈局）

### Phase 2：Skill 引擎（2-3 週）
- [ ] 實作 Skill Registry（YAML 定義 + 動態載入 + 熱更新）
- [ ] 實作 MCP Tool Server 框架
- [ ] 整合 Qdrant / pgvector 向量儲存 + RAG Pipeline
- [ ] 實作 Compaction Pipeline（MAF 內建策略組合）

### Phase 3：RBAC + 雙 UI（2-3 週）
- [ ] 實作認證系統（JWT + 角色定義 + RBAC Middleware）
- [ ] 實作輸入/輸出護欄 Pipeline
- [ ] 建立 pnpm monorepo（shared + user-app + admin-app）
- [ ] User App（對話 + SSE 串流 + Agent 覆蓋層 + 圖表）
- [ ] Admin App（用戶管理 + LLM Provider + Skill/MCP + Log + Metrics）
- [ ] Avalonia Desktop UI（共用 API Client SDK）

### Phase 4：場景落地（每個場景 2-4 週）
- [ ] Infra Agent：ELK/Grafana Skill + 報告模板
- [ ] Trading Agent：交易 API Skill + 指標引擎 + 回測
- [ ] Manufacturing Agent：資料收集 Skill + 模擬引擎

---

*分析完成日期：2026-06-07*
*v3 修訂：開源優先審計、Web UI → React 雙 App、Redis → Valkey、DB/LLM 抽象化、RBAC 權限系統*
*研究來源：FutureAGI, TokenMix.ai, Mavik Labs, Factory.ai, Microsoft Agent Framework Docs, Google ADK, Cloudflare Sessions API, SimpleMem, xMemory, A-RAG, Qdrant/Weaviate .NET SDKs*
