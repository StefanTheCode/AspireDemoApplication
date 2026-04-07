import { useEffect, useState, useCallback } from 'react'
import { fetchProducts, createOrder, type Product, type CreateOrderRequest } from '../api/client'

// -----------------------------------------------------------------------
// Catalog Page
// -----------------------------------------------------------------------
// Lists all products from the Catalog API (which reads from PostgreSQL
// through Redis cache). Users can add products to a cart and place an order.
//
// HOW ASPIRE HELPS:
//   - The Catalog API URL is injected into Vite by Aspire via environment variables
//   - Every fetch() call generates a distributed trace visible in the Aspire Dashboard
//   - First load = cache MISS (you'll see a PostgreSQL query in traces)
//   - Second load within 30s = cache HIT (much faster, no DB query in traces)
// -----------------------------------------------------------------------

interface CartItem {
  product: Product
  quantity: number
}

export default function CatalogPage() {
  const [products, setProducts] = useState<Product[]>([])
  const [cart, setCart] = useState<CartItem[]>([])
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState<string | null>(null)
  const [orderSuccess, setOrderSuccess] = useState<number | null>(null)
  const [submitting, setSubmitting] = useState(false)
  const [customerName, setCustomerName] = useState('')
  const [customerEmail, setCustomerEmail] = useState('')

  useEffect(() => {
    fetchProducts()
      .then(setProducts)
      .catch(e => setError(e.message))
      .finally(() => setLoading(false))
  }, [])

  const addToCart = useCallback((product: Product) => {
    setCart(prev => {
      const existing = prev.find(item => item.product.id === product.id)
      if (existing) {
        return prev.map(item =>
          item.product.id === product.id
            ? { ...item, quantity: item.quantity + 1 }
            : item
        )
      }
      return [...prev, { product, quantity: 1 }]
    })
  }, [])

  const removeFromCart = useCallback((productId: number) => {
    setCart(prev => prev.filter(item => item.product.id !== productId))
  }, [])

  const placeOrder = async () => {
    if (cart.length === 0 || !customerName || !customerEmail) return

    setSubmitting(true)
    setError(null)
    try {
      const request: CreateOrderRequest = {
        customerName,
        customerEmail,
        items: cart.map(item => ({
          productId: item.product.id,
          productName: item.product.name,
          unitPrice: item.product.price,
          quantity: item.quantity,
        })),
      }
      const order = await createOrder(request)
      setOrderSuccess(order.id)
      setCart([])
      setCustomerName('')
      setCustomerEmail('')
      // Clear success message after 5 seconds
      setTimeout(() => setOrderSuccess(null), 5000)
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Failed to create order')
    } finally {
      setSubmitting(false)
    }
  }

  const total = cart.reduce((sum, item) => sum + item.product.price * item.quantity, 0)

  if (loading) return <div className="loading">Loading products...</div>
  if (error && products.length === 0) return <div className="error">{error}</div>

  return (
    <div>
      <h2 className="page-title">Product Catalog</h2>

      {/* Product Grid */}
      <div className="product-grid">
        {products.map(product => (
          <div key={product.id} className="product-card">
            <img src={product.imageUrl} alt={product.name} />
            <div className="product-info">
              <span className="product-category">{product.category}</span>
              <h3>{product.name}</h3>
              <p className="product-description">{product.description}</p>
              <div className="product-footer">
                <span className="product-price">${product.price.toFixed(2)}</span>
                <span className="stock-badge">{product.stockQuantity} in stock</span>
              </div>
              <button
                className="btn btn-primary btn-sm"
                style={{ marginTop: '0.75rem', width: '100%' }}
                onClick={() => addToCart(product)}
              >
                Add to Cart
              </button>
            </div>
          </div>
        ))}
      </div>

      {/* Cart & Order Form */}
      {cart.length > 0 && (
        <div className="order-section">
          <h3 className="section-title">Your Cart</h3>
          <div className="order-form">
            <div className="cart-summary">
              {cart.map(item => (
                <div key={item.product.id} className="cart-item">
                  <span>
                    {item.product.name} x{item.quantity}
                    <button
                      className="btn btn-sm"
                      style={{ marginLeft: '0.5rem', background: 'transparent', color: '#dc2626', padding: '0.1rem 0.4rem' }}
                      onClick={() => removeFromCart(item.product.id)}
                    >
                      ✕
                    </button>
                  </span>
                  <span>${(item.product.price * item.quantity).toFixed(2)}</span>
                </div>
              ))}
              <div className="cart-total">
                <span>Total</span>
                <span>${total.toFixed(2)}</span>
              </div>
            </div>

            <div className="form-row">
              <div className="form-group">
                <label htmlFor="name">Your Name</label>
                <input
                  id="name"
                  type="text"
                  placeholder="Jane Developer"
                  value={customerName}
                  onChange={e => setCustomerName(e.target.value)}
                />
              </div>
              <div className="form-group">
                <label htmlFor="email">Email</label>
                <input
                  id="email"
                  type="email"
                  placeholder="jane@example.com"
                  value={customerEmail}
                  onChange={e => setCustomerEmail(e.target.value)}
                />
              </div>
            </div>

            <button
              className="btn btn-primary"
              onClick={placeOrder}
              disabled={submitting || !customerName || !customerEmail}
            >
              {submitting ? 'Placing Order...' : `Place Order ($${total.toFixed(2)})`}
            </button>

            {error && <div className="error" style={{ marginTop: '1rem' }}>{error}</div>}
          </div>
        </div>
      )}

      {/* Success Message */}
      {orderSuccess && (
        <div className="success-message">
          Order #{orderSuccess} created successfully! The Python fulfillment worker will
          process it shortly. Check the <strong>Orders</strong> page or the <strong>Aspire Dashboard</strong> to
          watch it get fulfilled.
        </div>
      )}
    </div>
  )
}
