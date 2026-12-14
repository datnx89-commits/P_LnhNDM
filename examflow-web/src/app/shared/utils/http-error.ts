import { HttpErrorResponse } from '@angular/common/http';

interface ProblemPayload {
  detail?: string;
  title?: string;
  message?: string;
  errors?: Record<string, string[]>;
}

// Trích xuất đúng thông báo lỗi từ Backend (RFC 9457 / ModelState / lỗi mạng).
export function extractApiError(err: HttpErrorResponse, fallback: string): string {
  if (err.status === 0) {
    return 'Không thể kết nối đến máy chủ. Vui lòng kiểm tra Backend đã chạy chưa.';
  }

  let body: unknown = err.error;
  if (typeof body === 'string') {
    const trimmed = body.trim();
    if (trimmed.startsWith('{')) {
      try {
        body = JSON.parse(trimmed);
      } catch {
        return trimmed || fallback;
      }
    } else if (trimmed) {
      return trimmed;
    }
  }

  if (body && typeof body === 'object') {
    const problem = body as ProblemPayload;
    if (problem.detail) return problem.detail;
    if (problem.message) return problem.message;
    if (problem.errors) {
      const firstError = Object.values(problem.errors).flat()[0];
      if (firstError) return firstError;
    }
    if (problem.title) return problem.title;
  }

  return fallback;
}
