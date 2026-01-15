use futures_util::{SinkExt, StreamExt};
use tokio_tungstenite::connect_async;
use serde_json::json;

#[tokio::main]
async fn main() {
    let url = url::Url::parse("ws://127.0.0.1:8080/").unwrap();
    let (mut ws_stream, _) = connect_async(url).await.expect("Failed to connect");
    println!("Connected to mate-engine remote API");

    // send list_avatars
    let req = json!({"request_id":"1","command":"list_avatars"}).to_string();
    ws_stream.send(tokio_tungstenite::tungstenite::Message::Text(req)).await.unwrap();

    // read one response
    if let Some(msg) = ws_stream.next().await {
        match msg {
            Ok(tokio_tungstenite::tungstenite::Message::Text(t)) => println!("RECV: {}", t),
            Ok(_) => (),
            Err(e) => println!("recv error: {}", e),
        }
    }
}