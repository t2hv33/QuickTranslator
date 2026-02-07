#!/bin/bash

# Create macOS .app bundle with icon
# Usage: ./create-app-bundle.sh

APP_NAME="Quick Translator"
BUNDLE_NAME="QuickTranslator.app"
PUBLISH_DIR="bin/Release/net8.0/osx-arm64/publish"
ICON_FILE="Assets/quicktrans-icon.icns"

echo "Creating macOS .app bundle..."

# Create bundle structure
mkdir -p "$PUBLISH_DIR/$BUNDLE_NAME/Contents/MacOS"
mkdir -p "$PUBLISH_DIR/$BUNDLE_NAME/Contents/Resources"

# Copy executable and dependencies
cp -r "$PUBLISH_DIR"/* "$PUBLISH_DIR/$BUNDLE_NAME/Contents/MacOS/" 2>/dev/null || true
rm -rf "$PUBLISH_DIR/$BUNDLE_NAME/Contents/MacOS/$BUNDLE_NAME"

# Copy icon
if [ -f "$ICON_FILE" ]; then
    cp "$ICON_FILE" "$PUBLISH_DIR/$BUNDLE_NAME/Contents/Resources/"
    echo "✓ Icon copied"
else
    echo "⚠ Icon file not found: $ICON_FILE"
fi

# Create Info.plist
cat > "$PUBLISH_DIR/$BUNDLE_NAME/Contents/Info.plist" << EOF
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
    <key>CFBundleName</key>
    <string>Quick Translator</string>
    <key>CFBundleDisplayName</key>
    <string>Quick Translator</string>
    <key>CFBundleIdentifier</key>
    <string>com.quicktranslator.app</string>
    <key>CFBundleVersion</key>
    <string>1.0.0</string>
    <key>CFBundleShortVersionString</key>
    <string>1.0.0</string>
    <key>CFBundlePackageType</key>
    <string>APPL</string>
    <key>CFBundleSignature</key>
    <string>????</string>
    <key>CFBundleExecutable</key>
    <string>QuickTranslator.Avalonia</string>
    <key>CFBundleIconFile</key>
    <string>quicktrans-icon.icns</string>
    <key>LSMinimumSystemVersion</key>
    <string>10.15</string>
    <key>NSHighResolutionCapable</key>
    <true/>
</dict>
</plist>
EOF

echo "✓ Info.plist created"

# Make executable
chmod +x "$PUBLISH_DIR/$BUNDLE_NAME/Contents/MacOS/QuickTranslator.Avalonia"

echo ""
echo "✅ App bundle created: $PUBLISH_DIR/$BUNDLE_NAME"
echo ""
echo "To test, run:"
echo "  open $PUBLISH_DIR/$BUNDLE_NAME"
echo ""
echo "Icon should now appear in Command+Tab!"
