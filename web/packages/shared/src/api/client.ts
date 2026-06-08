import type { ApiError, AuthResponse, LoginRequest, RegisterRequest, Session, LlmProvider, ModelInfo, SkillDefinition, CreateChatRequest, CreateChatResponse } from '../types/api';

const API_BASE_URL = import.meta.env.VITE_API_URL || 'http://localhost:5000';

class ApiClient {
  private accessToken: string | null = null;
  private refreshToken: string | null = null;

  constructor() {
    // Load tokens from localStorage
    this.accessToken = localStorage.getItem('accessToken');
    this.refreshToken = localStorage.getItem('refreshToken');
  }

  setTokens(accessToken: string, refreshToken: string) {
    this.accessToken = accessToken;
    this.refreshToken = refreshToken;
    localStorage.setItem('accessToken', accessToken);
    localStorage.setItem('refreshToken', refreshToken);
  }

  clearTokens() {
    this.accessToken = null;
    this.refreshToken = null;
    localStorage.removeItem('accessToken');
    localStorage.removeItem('refreshToken');
  }

  isAuthenticated(): boolean {
    return !!this.accessToken;
  }

  private async request<T>(
    endpoint: string,
    options: RequestInit = {}
  ): Promise<T> {
    const url = `${API_BASE_URL}${endpoint}`;
    const headers: Record<string, string> = {
      'Content-Type': 'application/json',
      ...(options.headers as Record<string, string>),
    };

    if (this.accessToken) {
      headers['Authorization'] = `Bearer ${this.accessToken}`;
    }

    try {
      const response = await fetch(url, {
        ...options,
        headers,
      });

      if (!response.ok) {
        const error: ApiError = await response.json().catch(() => ({
          error: 'UnknownError',
          message: response.statusText,
        }));
        throw error;
      }

      // Handle empty responses
      const text = await response.text();
      return text ? JSON.parse(text) : ({} as T);
    } catch (error) {
      // If 401, try to refresh token
      if ((error as ApiError).error === 'Unauthorized' && this.refreshToken) {
        try {
          await this.refresh();
          // Retry the request
          return this.request<T>(endpoint, options);
        } catch {
          this.clearTokens();
          throw error;
        }
      }
      throw error;
    }
  }

  // Auth endpoints
  async login(data: LoginRequest): Promise<AuthResponse> {
    const response = await this.request<AuthResponse>('/api/auth/login', {
      method: 'POST',
      body: JSON.stringify(data),
    });
    this.setTokens(response.accessToken, response.refreshToken);
    return response;
  }

  async register(data: RegisterRequest): Promise<AuthResponse> {
    const response = await this.request<AuthResponse>('/api/auth/register', {
      method: 'POST',
      body: JSON.stringify(data),
    });
    this.setTokens(response.accessToken, response.refreshToken);
    return response;
  }

  async refresh(): Promise<void> {
    if (!this.refreshToken) throw new Error('No refresh token');

    const response = await fetch(`${API_BASE_URL}/api/auth/refresh`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ refreshToken: this.refreshToken }),
    });

    if (!response.ok) {
      this.clearTokens();
      throw new Error('Refresh failed');
    }

    const data: AuthResponse = await response.json();
    this.setTokens(data.accessToken, data.refreshToken);
  }

  async logout(): Promise<void> {
    this.clearTokens();
  }

  // Chat endpoints
  async createChat(data: CreateChatRequest): Promise<CreateChatResponse> {
    return this.request<CreateChatResponse>('/api/chat', {
      method: 'POST',
      body: JSON.stringify(data),
    });
  }

  async getChat(sessionId: string): Promise<Session> {
    return this.request<Session>(`/api/chat/${sessionId}`);
  }

  async deleteChat(sessionId: string): Promise<void> {
    return this.request<void>(`/api/chat/${sessionId}`, {
      method: 'DELETE',
    });
  }

  // Session endpoints
  async getSessions(): Promise<Session[]> {
    return this.request<Session[]>('/api/sessions');
  }

  async getSession(sessionId: string): Promise<Session> {
    return this.request<Session>(`/api/sessions/${sessionId}`);
  }

  async deleteSession(sessionId: string): Promise<void> {
    return this.request<void>(`/api/sessions/${sessionId}`, {
      method: 'DELETE',
    });
  }

  // Model endpoints
  async getModels(): Promise<Record<string, ModelInfo[]>> {
    return this.request<Record<string, ModelInfo[]>>('/api/models');
  }

  async getModelsByProvider(providerName: string): Promise<ModelInfo[]> {
    return this.request<ModelInfo[]>(`/api/models/${providerName}`);
  }

  // Provider endpoints
  async getProviders(): Promise<LlmProvider[]> {
    return this.request<LlmProvider[]>('/api/providers');
  }

  // Skill endpoints
  async getSkills(): Promise<SkillDefinition[]> {
    return this.request<SkillDefinition[]>('/api/skills');
  }

  async getSkill(skillId: string): Promise<SkillDefinition> {
    return this.request<SkillDefinition>(`/api/skills/${skillId}`);
  }

  // Health endpoints
  async getHealth(): Promise<any> {
    return this.request<any>('/api/health');
  }
}

export const apiClient = new ApiClient();
