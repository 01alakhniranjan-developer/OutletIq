import { IsoDate } from './common.models';

export interface AuditLogDto {
  id: string;
  entityName: string;
  entityId: string;
  action: string;
  userName: string;
  timestamp: string;
  details?: string;
}

export interface AuditQuery {
  entityName?: string;
  from?: IsoDate;
  to?: IsoDate;
  page: number;
  pageSize: number;
}
