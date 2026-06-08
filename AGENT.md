# Agent Template Tool - AI Agent 開發指南

## 專案概述

這是一個企業級 Agent 模板工具平台，用於協助 IT 顧問分析評估各團隊/部門既有系統中導入客製化 Agent 的可行性與架構方案。

## 技術棧

### 後端
- **.NET 10** + ASP.NET Core Minimal API
- **Microsoft Agent Framework 1.0** (MAF)
- **Entity Framework Core** (支援 PostgreSQL / SQL Server / MySQL / Oracle / SQLite)
- **Valkey** (Redis 替代，BSD-3 授權)
- **Qdrant** (向量資料庫，Apache 2.0)
- **Ollama** (本地 LLM)

### 前端
- **React 19** + TypeScript + Vite
- **pnpm monorepo** (shared + user-app + admin-app)
- **SSE** (Server-Sent Events) 串流

### 桌面
- **Avalonia 11.3** (跨平台：Windows / macOS / Linux)

### 基礎設施
- **Podman / Docker Compose**
- **GitHub Actions** CI/CD

## 專案結構

```
agent_tool/
├── src/
│   ├── AgentTool.Core/          # 核心模型、配置、抽象
│   ├── AgentTool.Api/           # ASP.NET Core Web API
│   └── AgentTool.Desktop/       # Avalonia 桌面應用
├── web/
│   ├── packages/
│   │   ├── shared/              # 共用程式碼 (API Client, Components, Hooks, Types)
│   │   ├── user-app/            # 用戶 UI (React SPA, :80)
│   │   └── admin-app/           # 管理員 UI (React SPA, :8080)
│   ├── pnpm-workspace.yaml
│   └── package.json
├── compose.yml                  # Docker/Podman Compose 配置
├── .github/workflows/ci.yml    # CI/CD 配置
└── docs/                        # 文件目錄
```

## 開發環境設定

### 前置需求
- .NET SDK 10.0+
- Node.js 20 LTS+
- pnpm 9+
- Podman 或 Docker

### 啟動開發環境

```bash
# 1. 啟動基礎設施
podman compose up -d postgres valkey qdrant ollama

# 2. 啟動後端 API
cd src/AgentTool.Api
dotnet run

# 3. 啟動前端 (另一個終端)
cd web
pnpm install
pnpm dev
```

### 存取點
- User App: http://localhost:5173
- Admin App: http://localhost:5174
- API: http://localhost:5000
- API Swagger: http://localhost:5000/swagger

## 核心概念

### 角色權限 (RBAC)

系統有 5 個角色層級：

1. **User** - 基本對話、個人 Session
2. **PowerUser** - User + 個人 Skill、LLM 偏好
3. **Admin** - PowerUser + 用戶管理、全域 LLM、Log、所有人 Session
4. **SkillDeveloper** - PowerUser + 全域 Skill/MCP、Prompt Registry
5. **DevOps** - Admin + 部署/重啟、Debug、系統健康

### LLM Provider 動態發現

系統支援多種 LLM Provider，並透過 API 自動發現可用模型：

- OpenAI / Azure OpenAI
- Anthropic Claude
- Google Gemini
- xAI Grok
- GitHub Copilot
- Ollama (本地)
- llama.cpp (本地)
- 自訂 OpenAI 相容 API

### Skill 引擎

Skill 透過 YAML 定義，支援：
- 動態載入和熱更新
- MCP (Model Context Protocol) 工具呼叫
- RAG (Retrieval-Augmented Generation) 整合

### 資料庫抽象

透過 Config 切換不同 RDBMS：
- PostgreSQL (預設)
- SQL Server
- MySQL
- Oracle
- SQLite (開發/桌面)

## 開發指南

### 新增 API Endpoint

1. 在 `src/AgentTool.Api/Endpoints/` 建立新的 endpoint 檔案
2. 使用 Minimal API 風格
3. 加入適當的 RBAC 權限控制

```csharp
app.MapGet("/api/example", () => "Hello")
   .RequireAuthorization(policy => policy.RequireRole("User"));
```

### 新增前端頁面

1. 在 `web/packages/user-app/src/pages/` 或 `admin-app/src/pages/` 建立頁面
2. 使用 React Router 加入路由
3. 使用 shared package 的 components 和 hooks

### 新增 Skill

1. 在 `skills/` 目錄建立 YAML 定義
2. 定義 metadata、triggers、tools、rag、prompts、constraints
3. 系統會自動載入並註冊

## 測試

```bash
# 後端測試
dotnet test

# 前端測試
cd web
pnpm test
```

## 部署

### 開發環境
```bash
podman compose up
```

### 生產環境
```bash
podman compose -f compose.prod.yml up -d
```

## 相關文件

- [ANALYSIS.md](docs/ANALYSIS.md) - 完整分析報告
- [ARCHITECTURE.md](docs/ARCHITECTURE.md) - 系統架構設計
- [STACK_DECISION.md](docs/STACK_DECISION.md) - 技術棧決策
- [SCENARIOS.md](docs/SCENARIOS.md) - 三大場景設計
- [PLAN.md](docs/PLAN.md) - 實作規劃
- [OPEN_SOURCE_AUDIT.md](docs/OPEN_SOURCE_AUDIT.md) - 開源授權審計

## 聯繫

如有問題，請參考 PROJECT_HANDOFF.md 了解當前開發狀態。
