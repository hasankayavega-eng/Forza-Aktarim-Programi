#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
Forza API Test & POST Aracı
Postman Koleksiyonu (FORA TEST.postman_collection.json) baz alınarak hazırlanmıştır.

Kullanım:
    python forza_api_tester.py
    python forza_api_tester.py --url https://forza.vegayazilim.com.tr:8805 --user Admin --pass 1233
    python forza_api_tester.py --endpoint /api/Warehouses/add --method POST
"""

import sys
import json
import argparse
import urllib.request
import ssl
import time

if sys.platform == 'win32':
    try:
        sys.stdout.reconfigure(encoding='utf-8')
        sys.stderr.reconfigure(encoding='utf-8')
    except:
        pass

DEFAULT_URL = "https://forza.vegayazilim.com.tr:8805"
DEFAULT_USER = "Admin"
DEFAULT_PASS = "1233"

# Postman koleksiyonundaki hazır örnekler
SAMPLE_TEMPLATES = {
    "login": {
        "endpoint": "/api/auth/login",
        "method": "POST",
        "payload": {
            "Email": "Admin",
            "Password": "1233"
        }
    },
    "warehouse_add": {
        "endpoint": "/api/Warehouses/add",
        "method": "POST",
        "payload": {
            "name": "MERKEZ DEPO",
            "groupCode": "1",
            "address": "Organize Sanayi Bölgesi No:10",
            "postCode": "06730",
            "buildingName": "A Blok",
            "doorNumber": "1",
            "buildingNumber": "10"
        }
    },
    "customer_add": {
        "endpoint": "/api/Customers/add",
        "method": "POST",
        "payload": {
            "Name": "Örnek Cari Ltd. Şti.",
            "ShortName": "Örnek Cari",
            "CustomerNumber": "120.01.001",
            "IsCompany": True,
            "Vkn": "290514533",
            "TaxOffice": "Çankaya VD",
            "Email": "info@ornek.com",
            "Phone": "05551234567"
        }
    },
    "product_add": {
        "endpoint": "/api/Products/add",
        "method": "POST",
        "payload": {
            "code": "STK-001",
            "name": "Örnek Ürün",
            "shortName": "Örnek",
            "typeNo": 1,
            "isInventoryTrack": True,
            "valueAddedTaxRate": 20.0
        }
    },
    "warehouses_get": {
        "endpoint": "/api/Warehouses/getall",
        "method": "GET",
        "payload": None
    },
    "categories_get": {
        "endpoint": "/api/Categories/getall",
        "method": "GET",
        "payload": None
    }
}

def create_ssl_context():
    ctx = ssl.create_default_context()
    ctx.check_hostname = False
    ctx.verify_mode = ssl.CERT_NONE
    return ctx

def login(base_url, username, password):
    url = base_url.rstrip("/") + "/api/auth/login"
    data = json.dumps({"Email": username, "Password": password}).encode("utf-8")
    req = urllib.request.Request(
        url,
        data=data,
        headers={"Content-Type": "application/json", "Accept": "application/json"},
        method="POST"
    )
    ctx = create_ssl_context()
    try:
        t0 = time.time()
        with urllib.request.urlopen(req, timeout=15, context=ctx) as resp:
            elapsed = int((time.time() - t0) * 1000)
            res = json.loads(resp.read().decode("utf-8"))
            token = res.get("token") or (res.get("data") or {}).get("token")
            return {"success": True, "token": token, "elapsed_ms": elapsed, "raw": res}
    except urllib.error.HTTPError as e:
        body = e.read().decode("utf-8", errors="replace")
        try:
            parsed = json.loads(body)
            msg = parsed.get("message") or parsed.get("Message") or body
        except:
            msg = body
        return {"success": False, "status": e.code, "message": msg, "raw": body}
    except Exception as e:
        return {"success": False, "status": 0, "message": str(e), "raw": ""}

def send_request(base_url, token, endpoint, method="POST", payload=None):
    if not endpoint.startswith("/"):
        endpoint = "/" + endpoint
    url = base_url.rstrip("/") + endpoint
    
    headers = {
        "Accept": "application/json"
    }
    if token:
        headers["Authorization"] = f"Bearer {token}"
        
    data = None
    if payload is not None and method.upper() in ["POST", "PUT", "PATCH"]:
        headers["Content-Type"] = "application/json; charset=utf-8"
        if isinstance(payload, str):
            data = payload.encode("utf-8")
        else:
            data = json.dumps(payload).encode("utf-8")
            
    req = urllib.request.Request(url, data=data, headers=headers, method=method.upper())
    ctx = create_ssl_context()
    
    t0 = time.time()
    try:
        with urllib.request.urlopen(req, timeout=30, context=ctx) as resp:
            elapsed = int((time.time() - t0) * 1000)
            body = resp.read().decode("utf-8", errors="replace")
            return {
                "success": True,
                "status": resp.status,
                "elapsed_ms": elapsed,
                "body": body
            }
    except urllib.error.HTTPError as e:
        elapsed = int((time.time() - t0) * 1000)
        body = e.read().decode("utf-8", errors="replace")
        return {
            "success": False,
            "status": e.code,
            "elapsed_ms": elapsed,
            "body": body
        }
    except Exception as e:
        elapsed = int((time.time() - t0) * 1000)
        return {
            "success": False,
            "status": 0,
            "elapsed_ms": elapsed,
            "body": str(e)
        }

def main():
    parser = argparse.ArgumentParser(description="Forza API Test Gönderici")
    parser.add_argument("--url", default=DEFAULT_URL, help=f"Forza Base URL (varsayılan: {DEFAULT_URL})")
    parser.add_argument("--user", default=DEFAULT_USER, help=f"Kullanıcı adı / Email (varsayılan: {DEFAULT_USER})")
    parser.add_argument("--pass", dest="password", default=DEFAULT_PASS, help=f"Şifre (varsayılan: {DEFAULT_PASS})")
    parser.add_argument("--endpoint", default="/api/Warehouses/add", help="Hedef API Endpoint (varsayılan: /api/Warehouses/add)")
    parser.add_argument("--method", default="POST", choices=["GET", "POST", "PUT", "DELETE"], help="HTTP Metodu")
    parser.add_argument("--sample", choices=list(SAMPLE_TEMPLATES.keys()), help="Hazır örnek istek seç (örn: warehouse_add, customer_add)")
    parser.add_argument("--data", help="JSON formatında istek gövdesi (belirtilmezse örnek şablon kullanılır)")
    args = parser.parse_args()

    print("=" * 60)
    print("⚡ FORZA API TEST BAŞLATILIYOR")
    print(f"🌐 Base URL      : {args.url}")
    print(f"👤 Kullanıcı Adı : {args.user}")
    print("=" * 60)

    # 1. Giriş ve Token Alma
    print("1️⃣  Kimlik Doğrulanıyor (/api/auth/login)...")
    login_res = login(args.url, args.user, args.password)
    if not login_res["success"]:
        print(f"❌ Giriş Başarısız! Hata: {login_res.get('message')}")
        print("Lütfen kullanıcı adı ve şifrenizi kontrol edin.")
        sys.exit(1)

    token = login_res["token"]
    print(f"✅ Giriş Başarılı! Token alındı ({login_res['elapsed_ms']} ms)")
    print(f"🔑 Token Preview : {token[:40]}...{token[-20:]}")
    print("-" * 60)

    # 2. Endpoint ve Payload Belirleme
    endpoint = args.endpoint
    method = args.method
    payload = None

    if args.sample:
        tpl = SAMPLE_TEMPLATES[args.sample]
        endpoint = tpl["endpoint"]
        method = tpl["method"]
        payload = tpl["payload"]
    elif args.data:
        try:
            payload = json.loads(args.data)
        except:
            payload = args.data
    elif method == "POST":
        payload = SAMPLE_TEMPLATES["warehouse_add"]["payload"]

    print(f"2️⃣  İstek Gönderiliyor: {method} {endpoint}")
    if payload:
        print("📦 İstek Gövdesi:")
        print(json.dumps(payload, indent=2, ensure_ascii=False) if isinstance(payload, dict) else str(payload))
    print("-" * 60)

    # 3. İsteği Gönder
    resp = send_request(args.url, token, endpoint, method, payload)
    
    status_icon = "✅" if resp["success"] else "⚠️"
    print(f"3️⃣  Yanıt Alındı: {status_icon} HTTP {resp['status']} ({resp['elapsed_ms']} ms)")
    print("📥 Yanıt Gövdesi:")
    try:
        parsed_body = json.loads(resp["body"])
        print(json.dumps(parsed_body, indent=2, ensure_ascii=False))
    except:
        print(resp["body"][:2000] if len(resp["body"]) > 2000 else resp["body"])
    print("=" * 60)

if __name__ == "__main__":
    main()
