const fs = require('fs');

const collectionPath = './postman_collection.json';
const collection = JSON.parse(fs.readFileSync(collectionPath, 'utf8'));

const TEST_EMAIL = "gp1@example.com";
const TEST_PASSWORD = "Gp123!";

function injectTestsAndAuth(items) {
    items.forEach(item => {
        if (item.item) {
            injectTestsAndAuth(item.item);
        } else if (item.request) {
            const urlPath = item.request.url.path.join('/');
            const method = item.request.method;

            // --- CHANGE: Rename the item to include Method and URL ---
            // This ensures it shows up in Newman logs and Discord
            item.name = `[${method}] /${urlPath}  (${item.name})`; 

            item.event = item.event || [];

            // 1. LOGIN ENDPOINT
            if (urlPath.toLowerCase().includes('auth/login')) {
                if (item.request.body && item.request.body.raw) {
                    item.request.body.raw = JSON.stringify({ email: TEST_EMAIL, password: TEST_PASSWORD }, null, 2);
                }

                item.event.push({
                    listen: "test",
                    script: {
                        exec: [
                            "pm.test('Login Successful', function () { pm.response.to.be.success; });",
                            "var data = pm.response.json();",
                            "if (data.token) { pm.globals.set('jwt_token', data.token); }",
                            "if (data.refreshToken) { pm.globals.set('refresh_token', data.refreshToken); }"
                        ],
                        type: "text/javascript"
                    }
                });
            } 
            
            // 2. REFRESH ENDPOINT
            else if (urlPath.toLowerCase().includes('auth/refresh')) {
                item.request.body = {
                    mode: "raw",
                    raw: JSON.stringify({ refreshToken: "{{refresh_token}}" }, null, 2),
                    options: { raw: { language: "json" } }
                };

                item.event.push({
                    listen: "test",
                    script: {
                        exec: [
                            "pm.test('Token Refreshed', function () { pm.response.to.be.success; });",
                            "var data = pm.response.json();",
                            "if (data.token) { pm.globals.set('jwt_token', data.token); }"
                        ],
                        type: "text/javascript"
                    }
                });
            }

            // 3. ALL OTHER ENDPOINTS
            else {
                item.request.auth = {
                    type: "bearer",
                    bearer: [{ key: "token", value: "{{jwt_token}}", type: "string" }]
                };

                item.event.push({
                    listen: "test",
                    script: {
                        exec: [
                            "pm.test('Status code is 2xx', function () { pm.response.to.be.success; });",
                            "pm.test('Response time < 1000ms', function () { pm.expect(pm.response.responseTime).to.be.below(1000); });"
                        ],
                        type: "text/javascript"
                    }
                });
            }
        }
    });
}

injectTestsAndAuth(collection.item);
fs.writeFileSync(collectionPath, JSON.stringify(collection, null, 2));
console.log('✅ Updated flow: Request names now include [METHOD] /url/path');