const fs = require('fs');

const collectionPath = './postman_collection.json';
const collection = JSON.parse(fs.readFileSync(collectionPath, 'utf8'));

// SET YOUR TEST CREDENTIALS HERE (Must match your Seeder)
const TEST_EMAIL = "gp1@example.com";
const TEST_PASSWORD = "Gp123!";

function injectTestsAndAuth(items) {
    items.forEach(item => {
        if (item.item) {
            injectTestsAndAuth(item.item);
        } else if (item.request) {
            const urlPath = item.request.url.path.join('/');
            item.event = item.event || [];

            // 1. Logic for LOGIN endpoint
            if (urlPath.toLowerCase().includes('auth/login')) {
                console.log('Found Login Endpoint: Injecting Credentials...');
                
                // Inject real credentials into the raw JSON body
                if (item.request.body && item.request.body.raw) {
                    const body = {
                        email: TEST_EMAIL,
                        password: TEST_PASSWORD
                    };
                    item.request.body.raw = JSON.stringify(body, null, 2);
                }

                item.event.push({
                    listen: "test",
                    script: {
                        exec: [
                            "pm.test('Login Successful', function () { pm.response.to.be.success; });",
                            "var data = pm.response.json();",
                            "if (data.token) {",
                            "    pm.globals.set('jwt_token', data.token);",
                            "    console.log('JWT Token captured for subsequent requests');",
                            "}"
                        ],
                        type: "text/javascript"
                    }
                });
            } 
            
            // 2. Logic for ALL OTHER endpoints (Inject Auth Header)
            else {
                item.request.auth = {
                    type: "bearer",
                    bearer: [
                        {
                            key: "token",
                            value: "{{jwt_token}}",
                            type: "string"
                        }
                    ]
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
console.log('✅ Injected Credentials, JWT Auth flow, and 2xx tests.');