import type { SSEEvent } from '../types/api';

export class SSEHandler {
  private eventSource: EventSource | null = null;
  private listeners: Map<string, ((data: any) => void)[]> = new Map();

  connect(url: string): void {
    this.eventSource = new EventSource(url);

    this.eventSource.onmessage = (event) => {
      try {
        const data = JSON.parse(event.data);
        this.emit('message', data);
      } catch (error) {
        console.error('Failed to parse SSE message:', error);
      }
    };

    this.eventSource.onerror = (error) => {
      console.error('SSE error:', error);
      this.emit('error', error);
    };

    // Listen for custom events
    const customEvents = ['session_created', 'user_message', 'assistant_message', 'chunk', 'status', 'done', 'error'];
    customEvents.forEach(eventName => {
      this.eventSource?.addEventListener(eventName, (event: any) => {
        try {
          const data = JSON.parse(event.data);
          this.emit(eventName, data);
        } catch (error) {
          console.error(`Failed to parse ${eventName} event:`, error);
        }
      });
    });
  }

  on(event: string, callback: (data: any) => void): void {
    if (!this.listeners.has(event)) {
      this.listeners.set(event, []);
    }
    this.listeners.get(event)!.push(callback);
  }

  off(event: string, callback: (data: any) => void): void {
    const callbacks = this.listeners.get(event);
    if (callbacks) {
      const index = callbacks.indexOf(callback);
      if (index > -1) {
        callbacks.splice(index, 1);
      }
    }
  }

  private emit(event: string, data: any): void {
    const callbacks = this.listeners.get(event);
    if (callbacks) {
      for (const callback of callbacks) {
        callback(data);
      }
    }
  }

  disconnect(): void {
    if (this.eventSource) {
      this.eventSource.close();
      this.eventSource = null;
    }
    this.listeners.clear();
  }
}

// Alternative: Use fetch with ReadableStream for POST requests
export async function fetchSSE(
  url: string,
  options: RequestInit,
  onEvent: (event: SSEEvent) => void
): Promise<void> {
  const response = await fetch(url, {
    ...options,
    headers: {
      ...options.headers,
      'Accept': 'text/event-stream',
    },
  });

  if (!response.ok) {
    throw new Error(`HTTP error! status: ${response.status}`);
  }

  const reader = response.body?.getReader();
  if (!reader) {
    throw new Error('No response body');
  }

  const decoder = new TextDecoder();
  let buffer = '';

  while (true) {
    const { done, value } = await reader.read();
    if (done) break;

    buffer += decoder.decode(value, { stream: true });
    const lines = buffer.split('\n');
    buffer = lines.pop() || '';

    let currentEvent = 'message';
    let currentData = '';

    for (const line of lines) {
      if (line.startsWith('event: ')) {
        currentEvent = line.slice(7);
      } else if (line.startsWith('data: ')) {
        currentData = line.slice(6);
      } else if (line === '') {
        if (currentData) {
          try {
            const data = JSON.parse(currentData);
            onEvent({ event: currentEvent, data });
          } catch (error) {
            console.error('Failed to parse SSE data:', error);
          }
        }
        currentEvent = 'message';
        currentData = '';
      }
    }
  }
}
