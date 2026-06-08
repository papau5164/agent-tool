import { useState, useCallback } from 'react';
import { fetchSSE } from '../api/sse';
import type { Message, SSEEvent } from '../types/api';

interface UseChatReturn {
  messages: Message[];
  sessionId: string | null;
  isLoading: boolean;
  error: string | null;
  sendMessage: (message: string, title?: string) => Promise<void>;
  clearChat: () => void;
}

export function useChat(): UseChatReturn {
  const [messages, setMessages] = useState<Message[]>([]);
  const [sessionId, setSessionId] = useState<string | null>(null);
  const [isLoading, setIsLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const sendMessage = useCallback(async (message: string, title?: string) => {
    setIsLoading(true);
    setError(null);

    // Add user message to UI immediately
    const userMessage: Message = {
      id: `temp-${Date.now()}`,
      sessionId: sessionId || '',
      role: 'User',
      content: message,
      timestamp: new Date().toISOString(),
    };
    setMessages(prev => [...prev, userMessage]);

    // Add placeholder for assistant message
    const assistantMessageId = `assistant-${Date.now()}`;
    const assistantMessage: Message = {
      id: assistantMessageId,
      sessionId: sessionId || '',
      role: 'Assistant',
      content: '',
      timestamp: new Date().toISOString(),
    };
    setMessages(prev => [...prev, assistantMessage]);

    try {
      const API_BASE_URL = import.meta.env.VITE_API_URL || 'http://localhost:5000';
      const token = localStorage.getItem('accessToken');

      await fetchSSE(
        `${API_BASE_URL}/api/chat/stream`,
        {
          method: 'POST',
          headers: {
            'Content-Type': 'application/json',
            'Authorization': `Bearer ${token}`,
          },
          body: JSON.stringify({
            sessionId,
            message,
            title,
          }),
        },
        (event: SSEEvent) => {
          switch (event.event) {
            case 'session_created':
              setSessionId(event.data.sessionId);
              break;
            case 'chunk':
              setMessages(prev =>
                prev.map(msg =>
                  msg.id === assistantMessageId
                    ? { ...msg, content: msg.content + event.data.text }
                    : msg
                )
              );
              break;
            case 'assistant_message':
              setMessages(prev =>
                prev.map(msg =>
                  msg.id === assistantMessageId ? event.data : msg
                )
              );
              break;
            case 'user_message':
              setMessages(prev =>
                prev.map(msg =>
                  msg.id === userMessage.id ? event.data : msg
                )
              );
              break;
            case 'error':
              setError(event.data.message);
              break;
            case 'done':
              setIsLoading(false);
              break;
          }
        }
      );
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to send message');
      setIsLoading(false);
    }
  }, [sessionId]);

  const clearChat = useCallback(() => {
    setMessages([]);
    setSessionId(null);
    setError(null);
  }, []);

  return {
    messages,
    sessionId,
    isLoading,
    error,
    sendMessage,
    clearChat,
  };
}
