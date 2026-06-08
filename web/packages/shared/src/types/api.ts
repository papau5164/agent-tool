// API Types matching backend models

export interface User {
  id: string;
  email: string;
  displayName: string;
  role: UserRole;
  isActive: boolean;
  createdAt: string;
  lastLoginAt?: string;
}

export type UserRole = 'User' | 'PowerUser' | 'Admin' | 'SkillDeveloper' | 'DevOps';

export interface Session {
  id: string;
  userId: string;
  title: string;
  status: SessionStatus;
  activeSkillId?: string;
  metadata: Record<string, any>;
  totalTokenUsage: TokenUsage;
  createdAt: string;
  updatedAt: string;
  expiresAt?: string;
  messages?: Message[];
}

export type SessionStatus = 'Idle' | 'Running' | 'WaitingForTool' | 'WaitingForHuman' | 'Completed' | 'Error';

export interface Message {
  id: string;
  sessionId: string;
  role: MessageRole;
  content: string;
  timestamp: string;
  metadata?: Record<string, any>;
  tokenUsage?: TokenUsage;
}

export type MessageRole = 'User' | 'Assistant' | 'System' | 'Tool';

export interface TokenUsage {
  promptTokens: number;
  completionTokens: number;
  totalTokens: number;
}

export interface LlmProvider {
  id: string;
  name: string;
  type: LlmProviderType;
  endpoint: string;
  defaultModel: string;
  isEnabled: boolean;
  isDefault: boolean;
  config: Record<string, any>;
  createdAt: string;
  updatedAt: string;
}

export type LlmProviderType = 'OpenAI' | 'Anthropic' | 'Gemini' | 'Ollama' | 'AzureOpenAI' | 'Custom';

export interface ModelInfo {
  id: string;
  displayName: string;
  object: string;
  created?: number;
  ownedBy: string;
  maxInputTokens?: number;
  maxOutputTokens?: number;
  capabilities: string[];
  status?: ModelStatus;
  pricing?: PricingInfo;
}

export type ModelStatus = 'Unknown' | 'Loaded' | 'Unloaded' | 'Loading' | 'Failed';

export interface PricingInfo {
  inputPerMillion?: number;
  outputPerMillion?: number;
  cachedInputPerMillion?: number;
}

export interface SkillDefinition {
  metadata: SkillMetadata;
  triggers?: SkillTriggers;
  tools: SkillTool[];
  rag?: SkillRagConfig;
  prompts: SkillPrompts;
  constraints?: SkillConstraints;
}

export interface SkillMetadata {
  id: string;
  name: string;
  version: string;
  description: string;
  tags: string[];
  author?: string;
  enabled: boolean;
}

export interface SkillTriggers {
  keywords: string[];
  intentPatterns: string[];
  contexts: string[];
}

export interface SkillTool {
  id: string;
  name: string;
  type: string;
  description: string;
  config: Record<string, any>;
  parameters: ToolParameter[];
}

export interface ToolParameter {
  name: string;
  type: string;
  description: string;
  required: boolean;
  default?: any;
}

export interface SkillRagConfig {
  enabled: boolean;
  collections: string[];
  maxResults: number;
  minScore: number;
  injectMode: string;
}

export interface SkillPrompts {
  system: string;
  intentDetection?: string;
  toolSelection?: string;
  responseFormat?: string;
}

export interface SkillConstraints {
  maxToolCalls: number;
  timeoutSeconds: number;
  allowedDomains: string[];
  blockedKeywords: string[];
  requireApproval: boolean;
}

// Auth types
export interface LoginRequest {
  email: string;
  password: string;
}

export interface RegisterRequest {
  email: string;
  password: string;
  displayName: string;
}

export interface AuthResponse {
  accessToken: string;
  refreshToken: string;
  expiresIn: number;
  tokenType: string;
  user: User;
}

export interface RefreshTokenRequest {
  refreshToken: string;
}

// Chat types
export interface CreateChatRequest {
  message: string;
  title?: string;
  providerId?: string;
  modelId?: string;
}

export interface CreateChatResponse {
  sessionId: string;
  userMessage: Message;
  assistantMessage: Message;
}

export interface StreamChatRequest {
  sessionId?: string;
  message: string;
  title?: string;
  providerId?: string;
  modelId?: string;
}

// SSE Event types
export interface SSEEvent {
  event: string;
  data: any;
}

// API Error
export interface ApiError {
  error: string;
  message: string;
  path?: string;
  timestamp?: string;
  stackTrace?: string;
}
