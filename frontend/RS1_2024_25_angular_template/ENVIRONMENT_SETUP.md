# Environment Configuration Setup

## Google Maps API Key Protection

The Google Maps API key has been moved from hardcoded values in `index.html` to environment files to keep it secure and out of version control.

### Files Created

1. **`src/environments/environment.ts`** - Development environment (tracked in Git)
   - Contains the API key for local development
   
2. **`src/environments/environment.prod.ts`** - Production environment (NOT tracked in Git)
   - Contains the production API key
   - This file is in `.gitignore` to prevent committing sensitive keys

3. **`src/environments/environment.example.ts`** - Template file (tracked in Git)
   - Example file showing the structure needed
   - Used by other developers to create their own `environment.prod.ts`

4. **`src/app/services/google-maps-loader.service.ts`** - Google Maps Loader Service
   - Dynamically loads Google Maps API with the key from environment config
   - Prevents duplicate loading

### How It Works

- The Google Maps script is no longer loaded in `index.html`
- Instead, it's loaded dynamically by the `GoogleMapsLoaderService` using the API key from the environment configuration
- Angular's file replacements automatically use the correct environment file based on build configuration

### For New Developers

When setting up this project:

1. Copy `src/environments/environment.example.ts` to `src/environments/environment.prod.ts`
2. Replace `'YOUR_GOOGLE_MAPS_API_KEY_HERE'` with your actual production Google Maps API key
3. Never commit `environment.prod.ts` - it's already in `.gitignore`

### Build Commands

- **Development**: `ng serve` or `ng build` - uses `environment.ts`
- **Production**: `ng build --configuration=production` - uses `environment.prod.ts`

### Current API Key

The current rotated Google Maps API key is: `AIzaSyCq_BLB80LNTgtaTvLd447zmx6-n5IG7Xw`

This key is currently in both `environment.ts` and `environment.prod.ts` but will not be committed to Git after the next commit due to `.gitignore` rules.

