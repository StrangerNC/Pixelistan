export interface PixelBlock {
  id: string;
  x: number;
  y: number;
  width: number;
  height: number;
  title: string;
  url: string | null;
  imageUrl: string | null;
  status: 'PendingModeration' | 'Active' | 'Rejected' | 'Removed';
  ownerUsername: string;
  purchasePrice: number;
  views: number;
  clicks: number;
  createdAt: string;
}

export interface User {
  id: string;
  email: string;
  username: string;
  role: 'User' | 'Admin';
  createdAt: string;
}

export interface AuthResult {
  accessToken: string;
  refreshToken: string;
  user: User;
}

export interface ValidationResult {
  isAvailable: boolean;
  price: number;
  conflictReason: string | null;
}

export interface UploadResult {
  uploadId: string;
  url: string;
  width: number;
  height: number;
}

export interface Stats {
  totalBlocksSold: number;
  totalPixelsSold: number;
  onlineUsers: number;
  totalRevenue: number;
}
