export interface UserProfile {
  id: number;
  email: string;
  fullName: string;
  phone: string | null;
  avatarUrl: string | null;
  role: 'STUDENT' | 'LECTURER' | 'ADMIN';
  status: string;
  hasPassword: boolean;
  googleEmail: string | null;
  createdAt: string;
  updatedAt: string;
}

export interface UpdateProfileRequest {
  fullName: string;
  phone?: string | null;
  avatarUrl?: string | null;
}

export interface ChangePasswordRequest {
  currentPassword: string;
  newPassword: string;
}

export interface NotificationItem {
  id: number;
  type: string;
  title: string;
  message: string;
  referenceType?: string | null;
  referenceId?: number | null;
  isRead: boolean;
  readAt?: string | null;
  createdAt: string;
}

export interface PagedNotificationsResponse {
  items: NotificationItem[];
  pagination: {
    page: number;
    pageSize: number;
    totalItems: number;
    totalPages: number;
  };
  meta?: {
    unreadCount: number;
  };
}
