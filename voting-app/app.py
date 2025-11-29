from flask import Flask, render_template, request
import redis
import os

app = Flask(__name__)
redis_host = os.getenv("REDIS_HOST","redis")
r =redis.Redis(host=redis_host, port=6379, decode_responses=True)

@app.route("/")
def home():
    return render_template("index.html")

@app.route("/votingApp", methods=["POST"])
def voteCount():
    data = request.get_json()
    print("Received data:", data)
    r.incr(data.get("nomine"))
    return {"msg":"sucess"},200


@app.route("/result")
def result():
    print(r.get("dog"))
    print(r.get("cat"))
    data = {
        "dog": r.get("dog") or 0,
        "cat": r.get("cat") or 0

    }

    return data, 200



@app.route("/thanks")
def thankYou():
    return """
    <!DOCTYPE html>
    <html>
    <head>
        <title>Thank You!</title>
        <style>
            body {
                font-family: Arial, sans-serif;
                background: linear-gradient(to right, #e0f7fa, #80deea);
                display: flex;
                flex-direction: column;
                justify-content: center;
                align-items: center;
                min-height: 100vh;
                margin: 0;
            }

            h1 {
                color: #00796b;
                font-size: 3em;
                text-align: center;
                margin-bottom: 20px;
            }

            p {
                font-size: 1.2em;
                color: #004d40;
                text-align: center;
            }

            .button {
                margin-top: 30px;
                padding: 12px 30px;
                font-size: 1em;
                color: #fff;
                background-color: #00796b;
                border: none;
                border-radius: 8px;
                cursor: pointer;
                transition: all 0.3s ease;
                text-decoration: none;
            }

            .button:hover {
                background-color: #004d40;
            }
        </style>
    </head>
    <body>
        <h1>Thanks For Voting!</h1>
        <p>Your vote has been successfully recorded.</p>
        <a href="/" class="button">Back to Vote</a>
    </body>
    </html>
    """



if __name__ == "__main__":
    app.run(host="0.0.0.0", port=5000, debug=True)