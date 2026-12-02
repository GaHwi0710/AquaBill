import React from 'react';
import { Badge } from '../ui/Badge';

const STATUS_MAP = {
  active: { label: 'Đang hoạt động', tone: 'success' },
  inactive: { label: 'Ngừng hoạt động', tone: 'neutral' },
  broken: { label: 'Hỏng đồng hồ', tone: 'danger' },
  replaced: { label: 'Đã thay thế', tone: 'warning' },
  draft: { label: 'Bản nháp', tone: 'neutral' },
  issued: { label: 'Đã phát hành', tone: 'warning' },
  unpaid: { label: 'Chưa thanh toán', tone: 'warning' },
  partial: { label: 'Thanh toán một phần', tone: 'secondary' },
  paid: { label: 'Đã thanh toán', tone: 'success' },
  overdue: { label: 'Quá hạn', tone: 'danger' },
  cancelled: { label: 'Đã hủy', tone: 'neutral' },
  open: { label: 'Đang mở kỳ', tone: 'primary' },
  closed: { label: 'Đã chốt kỳ', tone: 'neutral' },
  cash: { label: 'Tiền mặt', tone: 'neutral' },
  bank_transfer: { label: 'Chuyển khoản', tone: 'primary' },
  normal: { label: 'Bình thường', tone: 'success' },
  rollover: { label: 'Quay vòng', tone: 'warning' },
  replacement: { label: 'Thay đồng hồ', tone: 'secondary' },
  broken_estimate: { label: 'Ước tính hỏng', tone: 'danger' },
};

export function StatusBadge({ status }) {
  const cfg = STATUS_MAP[status] || { label: status || 'Không xác định', tone: 'neutral' };
  return (
    <Badge tone={cfg.tone}>
      <span className="w-1.5 h-1.5 rounded-full bg-current opacity-80" />
      {cfg.label}
    </Badge>
  );
}
