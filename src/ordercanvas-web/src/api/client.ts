// -----------------------------------------------------------------------
// API Client for OrderCanvas Frontend
// -----------------------------------------------------------------------
// All API calls go through the Vite proxy (/api/catalog, /api/orders).
// The proxy forwards requests to the real backend APIs whose URLs are
// injected by Aspire as environment variables.
//
// WITHOUT ASPIRE:
//   You'd hardcode http://localhost:5100 and http://localhost:5200 here
//   and pray the ports don't conflict. If they change, you'd have to
//   update this file, docker-compose, and every .env file manually.
//
// WITH ASPIRE:
//   The Vite config reads the API URLs from environment variables that
//   Aspire injects automatically. The frontend just calls /api/* and
//   doesn't care about ports or hostnames.
// -----------------------------------------------------------------------

export interface Product {
  id: number
  name: string
  description: string
  price: number
  category: string
  imageUrl: string
  stockQuantity: number
}

export interface OrderItem {
  id?: number
  orderId?: number
  productId: number
  productName: string
  unitPrice: number
  quantity: number
}

export interface Order {
  id: number
  customerName: string
  customerEmail: string
  createdAt: string
  fulfilledAt: string | null
  status: string
  totalAmount: number
  items: OrderItem[]
}

export interface CreateOrderRequest {
  customerName: string
  customerEmail: string
  items: {
    productId: number
    productName: string
    unitPrice: number
    quantity: number
  }[]
}

// --- Catalog API ---

export async function fetchProducts(): Promise<Product[]> {
  const res = await fetch('/api/catalog/products')
  if (!res.ok) throw new Error(`Failed to fetch products: ${res.status}`)
  return res.json()
}

export async function fetchProduct(id: number): Promise<Product> {
  const res = await fetch(`/api/catalog/products/${id}`)
  if (!res.ok) throw new Error(`Failed to fetch product ${id}: ${res.status}`)
  return res.json()
}

// --- Orders API ---

export async function createOrder(order: CreateOrderRequest): Promise<Order> {
  const res = await fetch('/api/orders/orders', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(order),
  })
  if (!res.ok) throw new Error(`Failed to create order: ${res.status}`)
  return res.json()
}

export async function fetchOrders(): Promise<Order[]> {
  const res = await fetch('/api/orders/orders')
  if (!res.ok) throw new Error(`Failed to fetch orders: ${res.status}`)
  return res.json()
}

export async function fetchOrder(id: number): Promise<Order> {
  const res = await fetch(`/api/orders/orders/${id}`)
  if (!res.ok) throw new Error(`Failed to fetch order ${id}: ${res.status}`)
  return res.json()
}
