import { useEffect, useState } from 'react'
import { fetchOrders, type Order } from '../api/client'

// -----------------------------------------------------------------------
// Orders Page
// -----------------------------------------------------------------------
// Shows all orders and their fulfillment status.
// Auto-refreshes every 5 seconds so you can watch the Python fulfillment
// worker change orders from "Pending" to "Fulfilled" in real-time.
//
// HOW ASPIRE HELPS:
//   - Each refresh creates a new trace visible in the Aspire Dashboard
//   - You can see the Python worker's PUT /orders/{id}/fulfill calls in traces
//   - The status change from Pending → Fulfilled proves cross-service behavior
// -----------------------------------------------------------------------

export default function OrdersPage() {
  const [orders, setOrders] = useState<Order[]>([])
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState<string | null>(null)

  const loadOrders = () => {
    fetchOrders()
      .then(setOrders)
      .catch(e => setError(e.message))
      .finally(() => setLoading(false))
  }

  useEffect(() => {
    loadOrders()
    // Auto-refresh every 5 seconds to see fulfillment updates
    const interval = setInterval(loadOrders, 5000)
    return () => clearInterval(interval)
  }, [])

  if (loading) return <div className="loading">Loading orders...</div>
  if (error) return <div className="error">{error}</div>

  return (
    <div>
      <h2 className="page-title">Orders</h2>
      <p style={{ color: 'var(--color-text-muted)', marginBottom: '1.5rem', fontSize: '0.9rem' }}>
        Orders auto-refresh every 5 seconds. Watch the Python fulfillment worker change
        status from <strong>Pending</strong> to <strong>Fulfilled</strong>.
      </p>

      {orders.length === 0 ? (
        <div className="empty-state">
          <p>No orders yet. Go to <strong>Products</strong> to create one!</p>
        </div>
      ) : (
        <div className="orders-list">
          {orders.map(order => (
            <div key={order.id} className="order-card">
              <div className="order-header">
                <span className="order-id">Order #{order.id}</span>
                <span className={`status-badge status-${order.status}`}>
                  {order.status}
                </span>
              </div>
              <div className="order-meta">
                <div>{order.customerName} ({order.customerEmail})</div>
                <div>
                  Created: {new Date(order.createdAt).toLocaleString()}
                  {order.fulfilledAt && (
                    <> · Fulfilled: {new Date(order.fulfilledAt).toLocaleString()}</>
                  )}
                </div>
                <div style={{ fontWeight: 600, color: 'var(--color-primary)', marginTop: '0.25rem' }}>
                  Total: ${order.totalAmount.toFixed(2)}
                </div>
              </div>
              <ul className="order-items">
                {order.items.map((item, i) => (
                  <li key={i}>
                    {item.productName} × {item.quantity} - ${(item.unitPrice * item.quantity).toFixed(2)}
                  </li>
                ))}
              </ul>
            </div>
          ))}
        </div>
      )}
    </div>
  )
}
