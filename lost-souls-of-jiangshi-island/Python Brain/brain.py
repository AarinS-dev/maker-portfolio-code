from flask import Flask, request, jsonify

app = Flask(__name__)

@app.post("/send")
def verify_connection():
    data = request.get_json()
    received_message = data.get("message", "No message")
    
    print(f"\n[BRAIN] Received test ping: '{received_message}'")
    
    return jsonify({
        "status": "success",
        "reply": "Connection verified! Python received your data."
    })

if __name__ == "__main__":
    print("[SYSTEM] Starting minimal test server on port 5000...")
    app.run(host="0.0.0.0", port=5000)
