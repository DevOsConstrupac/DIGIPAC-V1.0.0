export interface AppNotification {
  id: number;
  title: string;
  message: string;
  link: string | null;
  module: string;
  entityType: string;
  entityId: number;
  department: string | null;
  departmentLabel: string;
  isRead: boolean;
  isCompleted: boolean;
  createdAtUtc: string;
}

export interface NotificationListResponse {
  items: AppNotification[];
  unreadCount: number;
}
