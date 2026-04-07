"""
OrderCanvas Fulfillment Worker (Python)
========================================

This is a simple Python service that simulates order fulfillment.
It proves that Aspire can orchestrate non-.NET services as first-class citizens.

HOW IT WORKS:
  1. Polls the Orders API every 10 seconds for orders with status "Pending"
  2. For each pending order, simulates processing (short delay)
  3. Calls PUT /orders/{id}/fulfill to mark the order as fulfilled
  4. Logs every step to stdout - Aspire captures these logs in the Dashboard

HOW ASPIRE HELPS:
  - The Orders API URL is injected as an environment variable by Aspire
    (no hardcoded localhost:PORT)
  - Aspire sets up OTEL_EXPORTER_OTLP_ENDPOINT so traces flow to the Dashboard
  - This script's stdout appears in the Aspire Dashboard's Logs view
  - The HTTP calls from Python → Orders API appear as distributed traces
  - Health and status are visible alongside .NET services in the same dashboard

WITHOUT ASPIRE:
  - You'd need to manually set ORDERS_API_URL in a .env file or docker-compose
  - You'd need a separate terminal to run this script
  - Logs would be in a different window, not correlated with .NET service logs
  - No distributed traces connecting Python calls to .NET API responses
"""

import os
import sys
import time
import logging
import requests

# -----------------------------------------------------------------------
# Configuration - Aspire injects these as environment variables
# -----------------------------------------------------------------------
# When the AppHost defines:
#   builder.AddPythonApp("fulfillment", ...)
#       .WithReference(ordersApi)
#
# Aspire injects environment variables like:
#   services__orders-api__https__0=https://localhost:XXXX
#   services__orders-api__http__0=http://localhost:XXXX
#
# We read these to discover the Orders API address.

def get_orders_api_url() -> str:
    """Discover the Orders API URL from Aspire-injected environment variables."""
    # Try HTTPS first, then HTTP
    url = os.environ.get("services__orders-api__https__0")
    if url:
        return url

    url = os.environ.get("services__orders-api__http__0")
    if url:
        return url

    # Fallback for running outside of Aspire (manual development)
    return "http://localhost:5200"


# -----------------------------------------------------------------------
# Logging setup - structured output that Aspire Dashboard can display
# -----------------------------------------------------------------------
logging.basicConfig(
    level=logging.INFO,
    format="%(asctime)s [%(levelname)s] %(message)s",
    datefmt="%Y-%m-%d %H:%M:%S",
    stream=sys.stdout,
)
logger = logging.getLogger("fulfillment-worker")

# Flush stdout immediately so Aspire sees logs in real-time
sys.stdout.reconfigure(line_buffering=True)


# -----------------------------------------------------------------------
# Main fulfillment loop
# -----------------------------------------------------------------------
POLL_INTERVAL_SECONDS = 10

def main():
    orders_api = get_orders_api_url()
    logger.info("=" * 60)
    logger.info("OrderCanvas Fulfillment Worker starting")
    logger.info(f"Orders API URL: {orders_api}")
    logger.info("=" * 60)

    while True:
        try:
            process_pending_orders(orders_api)
        except requests.ConnectionError:
            logger.warning("Cannot reach Orders API - will retry in %ds", POLL_INTERVAL_SECONDS)
        except Exception:
            logger.exception("Unexpected error during fulfillment cycle")

        time.sleep(POLL_INTERVAL_SECONDS)


def process_pending_orders(orders_api: str):
    """Fetch pending orders and fulfill each one."""
    response = requests.get(
        f"{orders_api}/orders",
        params={"status": "Pending"},
        timeout=10,
        verify=False,  # Allow self-signed certs from Aspire dev environment
    )
    response.raise_for_status()
    orders = response.json()

    if not orders:
        logger.info("No pending orders found. Waiting...")
        return

    logger.info(f"Found {len(orders)} pending order(s) to fulfill")

    for order in orders:
        order_id = order["id"]
        customer = order["customerName"]
        total = order["totalAmount"]

        logger.info(f"Processing Order #{order_id} for {customer} (${total:.2f})")

        # Simulate fulfillment work (packing, shipping, etc.)
        time.sleep(2)

        # Mark the order as fulfilled via the Orders API
        fulfill_response = requests.put(
            f"{orders_api}/orders/{order_id}/fulfill",
            timeout=10,
            verify=False,
        )
        fulfill_response.raise_for_status()

        logger.info(f"Order #{order_id} fulfilled successfully!")

    logger.info(f"Fulfillment cycle complete - processed {len(orders)} order(s)")


if __name__ == "__main__":
    main()
