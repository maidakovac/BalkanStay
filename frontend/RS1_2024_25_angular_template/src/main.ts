import { platformBrowserDynamic } from '@angular/platform-browser-dynamic';

import './app/logging/logger-bootstrap';
import { AppModule } from './app/app.module';

platformBrowserDynamic().bootstrapModule(AppModule, {
  ngZoneEventCoalescing: true
})
  .catch(err => appError(err));
