import { Role } from './common.models';
import { OutletRef } from './auth.models';

export interface OutletDto {
  id: string;
  code: string;
  name: string;
  city: string;
  area: string;
  isActive: boolean;
}

export interface CreateOutletRequest {
  code: string;
  name: string;
  city: string;
  area: string;
}

export interface UpdateOutletRequest {
  name: string;
  city: string;
  area: string;
  isActive: boolean;
}

export interface CategoryDto {
  id: string;
  name: string;
}

export interface ItemDto {
  id: string;
  sku: string;
  name: string;
  categoryId: string;
  categoryName: string;
  gstRate: number;
  unit: string;
  isActive: boolean;
}

export interface CreateItemRequest {
  sku: string;
  name: string;
  categoryId: string;
  gstRate: number;
  unit: string;
}

export interface UpdateItemRequest {
  name: string;
  categoryId: string;
  gstRate: number;
  unit: string;
  isActive: boolean;
}

/** Price at one outlet, excluding GST. */
export interface OutletPriceDto {
  itemId: string;
  sku: string;
  itemName: string;
  price: number;
}

export interface UpdatePricesRequest {
  prices: { itemId: string; price: number }[];
}

export interface UserDto {
  id: string;
  userName: string;
  fullName: string;
  role: Role;
  isActive: boolean;
  outlets: OutletRef[];
}

export interface CreateUserRequest {
  userName: string;
  fullName: string;
  password: string;
  role: Role;
  outletIds: string[];
}
