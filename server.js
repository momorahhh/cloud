
const express = require('express');
const bodyParser = require('body-parser');
const { v4: uuidv4 } = require('uuid');
const fs = require('fs');
const path = require('path');

const app = express();
const port = 3000;
const dbPath = path.join(__dirname, 'db.json');

// Middleware to parse JSON bodies
app.use(bodyParser.json());

// Function to read the database
function readDB() {
    try {
        const data = fs.readFileSync(dbPath, 'utf8');
        return JSON.parse(data);
    } catch (error) {
        // If the file doesn't exist or is invalid, start with an empty object
        return { keys: {} };
    }
}

// Function to write to the database
function writeDB(data) {
    fs.writeFileSync(dbPath, JSON.stringify(data, null, 2), 'utf8');
}

// --- API Endpoints ---

// Generate a new key
app.post('/generate-key', (req, res) => {
    const db = readDB();
    const newKey = uuidv4();
    
    db.keys[newKey] = {
        hwid: null, // Not locked to any hardware ID yet
        createdAt: new Date().toISOString()
    };
    
    writeDB(db);
    
    console.log(`Generated new key: ${newKey}`);
    res.status(201).json({ key: newKey });
});

// Verify a key
app.post('/verify-key', (req, res) => {
    const { key, hwid } = req.body;

    if (!key || !hwid) {
        return res.status(400).json({ success: false, message: 'Key and HWID are required.' });
    }

    const db = readDB();
    const keyData = db.keys[key];

    if (!keyData) {
        // Key does not exist
        return res.status(200).json({ success: false, message: 'Invalid key.' });
    }

    if (keyData.hwid === null) {
        // Key is valid and not yet locked, so lock it to the current user's HWID
        db.keys[key].hwid = hwid;
        writeDB(db);
        console.log(`Key ${key} has been locked to HWID ${hwid}`);
        return res.status(200).json({ success: true, message: 'Key activated successfully.' });
    }

    if (keyData.hwid === hwid) {
        // Key is valid and HWID matches
        return res.status(200).json({ success: true, message: 'Access granted.' });
    } else {
        // Key is locked to a different HWID
        return res.status(200).json({ success: false, message: 'This key is locked to another machine.' });
    }
});

// --- Frontend ---

// Serve the key generator page
app.get('/', (req, res) => {
    res.sendFile(path.join(__dirname, 'index.html'));
});


app.listen(port, () => {
    console.log(`Mellow Aim Key System running at http://localhost:${port}`);
});
