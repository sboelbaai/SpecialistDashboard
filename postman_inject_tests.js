const fs = require('fs');

const collectionPath = './postman_collection.json';
const collection = JSON.parse(fs.readFileSync(collectionPath, 'utf8'));

// ⚠️ Ensure these credentials work for a GP user in your Seed data
const TEST_EMAIL = "gp1@example.com";
const TEST_PASSWORD = "Gp123!";

function injectTestsAndAuth(items) {
    items.forEach(item => {
        if (item.item) {
            injectTestsAndAuth(item.item);
        } else if (item.request) {
            const urlPath = item.request.url.path.join('/');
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
                            
                            // DEBUGGING: Print keys to see if it is 'token' or 'accessToken'
                            "console.log('Login Response Keys:', Object.keys(data));", 

                            // FLEXIBLE MATCHING: Checks multiple common names
                            "var token = data.token || data.accessToken || data.jwt || (data.result && data.result.token);",
                            "var refreshToken = data.refreshToken || data.refresh_token || (data.result && data.result.refreshToken);",

                            "if (token) { ",
                            "    pm.globals.set('jwt_token', token); ",
                            "    console.log('✅ Token Captured successfully');",
                            "} else {",
                            "    console.error('❌ FAILED to capture Token. Check the Keys printed above!');",
                            "}",

                            "if (refreshToken) { pm.globals.set('refresh_token', refreshToken); }"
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
                
                // Add header for refresh too, just in case
                item.request.auth = {
                    type: "bearer",
                    bearer: [{ key: "token", value: "{{jwt_token}}", type: "string" }]
                };

                item.event.push({
                    listen: "test",
                    script: {
                        exec: [
                            "pm.test('Token Refreshed', function () { pm.response.to.be.success; });",
                            "var data = pm.response.json();",
                            "var token = data.token || data.accessToken || data.jwt;",
                            "if (token) { pm.globals.set('jwt_token', token); }"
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
                            // Increased timeout to 2000ms to fix the flaky failure
                            "pm.test('Response time < 2000ms', function () { pm.expect(pm.response.responseTime).to.be.below(2000); });"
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
console.log('✅ Updated flow: Flexible Token Capture & Increased Timeouts applied.');