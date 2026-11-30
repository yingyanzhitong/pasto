#!/usr/bin/env python3
"""使用隔离数据通过标准输入输出验证 Pasto MCP。"""

from concurrent.futures import ThreadPoolExecutor
import itertools
import json
import subprocess
import sys
from pathlib import Path
from tempfile import TemporaryDirectory


class Client:
    def __init__(self, command, directory):
        self.ids = itertools.count(1)
        self.process = subprocess.Popen(
            [*command, "--data-dir", str(directory)], stdin=subprocess.PIPE, stdout=subprocess.PIPE,
            stderr=subprocess.PIPE, text=True, encoding="utf-8", cwd=directory,
        )

    def send(self, request):
        self.process.stdin.write(json.dumps({"jsonrpc": "2.0", **request}) + "\n")
        self.process.stdin.flush()

    def request(self, method, params=None):
        identifier = next(self.ids)
        self.send({"id": identifier, "method": method, "params": params or {}})
        line = self.process.stdout.readline()
        assert line, f"无响应: {method}"
        response = json.loads(line)
        assert response["id"] == identifier
        return response

    def initialize(self):
        result = self.request("initialize", {
            "protocolVersion": "2025-11-25", "capabilities": {}, "clientInfo": {"name": "Pasto QA", "version": "1"}
        })["result"]
        assert result["protocolVersion"] == "2025-11-25"
        self.send({"method": "notifications/initialized"})

    def call(self, tool, **arguments):
        return self.request("tools/call", {"name": tool, "arguments": arguments})["result"]

    def close(self):
        self.process.stdin.close()
        assert self.process.wait(timeout=10) == 0, self.process.stderr.read()


def run(command, directory):
    clients = [Client(command, directory), Client(command, directory)]
    try:
        writer, reader = clients
        assert writer.request("tools/list")["error"]["code"] == -32002
        for client in clients:
            client.initialize()
        tools = writer.request("tools/list")["result"]["tools"]
        assert {tool["name"] for tool in tools} == {
            "search", "read_item", "create_item", "list_pinboards", "create_pinboard",
            "rename_pinboard", "add_item_to_pinboard",
        }
        assert writer.request("tools/call", {"name": "search", "arguments": {"limit": "5"}})["error"]["code"] == -32602
        board = writer.call("create_pinboard", name="测试分组")["structuredContent"]["id"]
        title = "MCP 合成内容 clipboard Windows"
        item = writer.call("create_item", content=title, list_id=board)["structuredContent"]["id"]
        result = reader.call("search", query="合成内容", pinboard_id=board)["structuredContent"]
        assert result["items"][0]["id"] == item and not result["hasMore"]
        assert reader.call("read_item", id=item)["content"][0]["text"] == title
        assert reader.call("read_item", id="99999")["isError"]
        assert reader.call("search", app="not found")["structuredContent"]["items"] == []
        assert writer.call("rename_pinboard", id=board, name="新分组")["structuredContent"]["name"] == "新分组"
        assert reader.call("list_pinboards")["structuredContent"]["pinboards"] == [{"id": board, "name": "新分组", "itemCount": 1}]
        second = reader.call("create_pinboard", name="第二组")["structuredContent"]["id"]
        assert writer.call("add_item_to_pinboard", item_id=item, pinboard_id=second)["structuredContent"]["pinboard_id"] == second
        assert reader.call("search", pinboard_id=board)["structuredContent"]["items"] == []
        color = writer.call("create_item", content="#00a3fF")["structuredContent"]["id"]
        colors = reader.call("search", type="color")["structuredContent"]["items"]
        assert len(colors) == 1 and (colors[0]["id"], colors[0]["type"], colors[0]["preview"]) == (color, "color", "#00a3fF")
        assert reader.call("search", type="text", query="00a3ff")["structuredContent"]["items"] == []
        assert reader.call("read_item", id=color)["content"][0]["text"] == "#00a3fF"
        writer.send({"method": "tools/call", "params": {"name": "create_item", "arguments": {"content": "notification must not write"}}})
        assert writer.call("search", query="notification must not write")["structuredContent"]["items"] == []
        with ThreadPoolExecutor(max_workers=2) as workers:
            tasks = [workers.submit(client.call, "create_item", content="并发去重样本") for client in clients]
            ids = [task.result()["structuredContent"]["id"] for task in tasks]
            assert ids[0] == ids[1]
        assert len(writer.call("search", query="并发去重")["structuredContent"]["items"]) == 1
        print("Pasto MCP stdio smoke passed: negotiation, discovery, validation, shared storage, tools, notifications")
    finally:
        for client in clients:
            client.close()


if __name__ == "__main__":
    if len(sys.argv) < 2:
        raise SystemExit("Usage: test-mcp.py <server executable> [arguments]")
    with TemporaryDirectory(prefix="pasto-mcp-test-") as path:
        # Resolve executable and DLL paths before switching to the isolated working directory.
        args = [str(Path(arg).resolve()) if Path(arg).is_file() else arg for arg in sys.argv[1:]]
        run(args, Path(path))
