import assert from "node:assert/strict";
import { readFile } from "node:fs/promises";
import { spawn, execFileSync } from "node:child_process";
const names = ["Authentication", "Series", "Chapters", "Library", "Community", "Notification"];
const paths = ["auth", "series", "chapters", "library", "comments", "notifications"];
const unhealthy = process.argv.includes("--expect-unhealthy");
async function get(url, status = 200, options) {
    const response = await fetch(url, { ...options, signal: AbortSignal.timeout(15000) });
    assert.equal(response.status, status, url);
    return response;
}
const page = await (await get("http://localhost:5080")).text();
assert.match(page, /data-gateway="http:\/\/localhost:5081"/);
assert.match(page, /api-client.js/);
await get("http://localhost:5080/js/api-client.js");
for (let i = 0; i < names.length; i++) {
    const name = names[i], key = name.toLowerCase();
    const result = await get("http://localhost:5081/api/" + paths[i] + "/health", unhealthy ? 503 : 200, { headers: { Origin: "http://localhost:5080" } });
    assert.equal(result.headers.get("access-control-allow-origin"), "http://localhost:5080");
    assert.deepEqual(await result.json(), { service: name, status: unhealthy ? "Unhealthy" : "Healthy" });
    const html = await (await get("http://localhost:5081/docs/" + key + "/swagger/index.html")).text();
    assert.match(html, /\.\/v1\/swagger.json/);
    const doc = await (await get("http://localhost:5081/docs/" + key + "/swagger/v1/swagger.json")).json();
    assert.deepEqual(Object.keys(doc.paths), ["/api/" + paths[i] + "/health"]);
    assert.equal(doc.servers[0].url, "/");
    for (const [probe, expected] of [["live", 200], ["ready", unhealthy ? 503 : 200]]) {
        const output = execFileSync("docker", ["compose", "exec", "-T", "gateway", "bash", "-c",
            'exec 3<>/dev/tcp/' + key + '/8080; printf "GET /health/' + probe + ' HTTP/1.1\\r\\nHost: ' + key + '\\r\\nConnection: close\\r\\n\\r\\n" >&3; head -n 1 <&3'], { encoding: "utf8" });
        assert.match(output, new RegExp("HTTP/1.1 " + expected));
    }
    console.log(name + ": gateway health, Swagger, CORS, probes passed");
}
for (const prefix of ["auth","users","series","authors","categories","chapters","library","comments","reviews","reports","notifications"]) {
    await get("http://localhost:5081/api/" + prefix, 404);
    await get("http://localhost:5081/api/" + prefix + "/not-implemented", 404);
}
const denied = await get("http://localhost:5081/api/series/health", unhealthy ? 503 : 200, { headers: { Origin: "http://untrusted.invalid" } });
assert.equal(denied.headers.get("access-control-allow-origin"), null);
if (unhealthy || process.argv.includes("--gateway-only")) process.exit(0);
const secrets = Object.fromEntries((await readFile(".env", "utf8")).trim().split("\n").filter(line => line && !line.startsWith("#")).map(line => {
    const index = line.indexOf("="); return [line.slice(0, index), line.slice(index + 1)];
}));
async function withApp(project, port, environment, extra, check) {
    const child = spawn("dotnet", ["run", "--no-build", "--no-restore", "--no-launch-profile", "--project", project], {
        env: { ...process.env, ...extra, ASPNETCORE_ENVIRONMENT: environment, ASPNETCORE_URLS: "http://localhost:" + port },
        stdio: ["ignore", "ignore", "ignore"]
    });
    try {
        let ready = false;
        for (let retry = 0; retry < 100; retry++) {
            if (child.exitCode !== null) throw new Error("Local app exited: " + project);
            try { await get("http://localhost:" + port + "/health/live"); ready = true; break; } catch {}
            await new Promise(resolve => setTimeout(resolve, 200));
        }
        assert.ok(ready, project);
        await check("http://localhost:" + port);
    } finally {
        child.kill("SIGTERM");
        await new Promise(resolve => child.once("exit", resolve));
    }
}
for (let i = 0; i < names.length; i++) {
    const n = names[i];
    const connection = "Server=localhost,14333;Database=" + n + "Db;User Id=joyleebook_" + n.toLowerCase() + ";Password=" + secrets[n.toUpperCase() + "_DB_PASSWORD"] + ";Encrypt=True;TrustServerCertificate=True;Connect Timeout=3";
    await withApp("services/JoyleeBook." + n + ".Api", 5101+i, "Development", { ConnectionStrings__Database: connection }, async base => {
        await get(base + "/swagger/index.html");
        const doc = await (await get(base + "/swagger/v1/swagger.json")).json();
        assert.equal(doc.servers[0].url, "/");
        await get(base + Object.keys(doc.paths)[0]);
    });
    console.log(n + ": direct local Swagger and SQL connection passed");
}
await withApp("gateway/JoyleeBook.Gateway", 5181, "Production", {}, async base => {
    for (const n of names) {
        await get(base + "/docs/" + n.toLowerCase() + "/swagger/index.html", 404);
        await get(base + "/docs/" + n.toLowerCase() + "/swagger/v1/swagger.json", 404);
    }
});
console.log("Production gateway docs disabled; all HTTP smoke checks passed.");
