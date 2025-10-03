import { Injectable } from '@angular/core';
import { environment } from '../../environments/environment';

@Injectable({
  providedIn: 'root'
})
export class GoogleMapsLoaderService {
  private static promise: Promise<void> | null = null;

  constructor() {}

  load(): Promise<void> {
    // If already loaded or loading, return the existing promise
    if (GoogleMapsLoaderService.promise) {
      return GoogleMapsLoaderService.promise;
    }

    // Check if Google Maps is already loaded
    if (typeof google !== 'undefined' && typeof (google as any).maps !== 'undefined') {
      return Promise.resolve();
    }

    // Load the Google Maps script
    GoogleMapsLoaderService.promise = new Promise<void>((resolve, reject) => {
      const script = document.createElement('script');
      script.src = `https://maps.googleapis.com/maps/api/js?key=${environment.googleMapsApiKey}`;
      script.async = true;
      script.defer = true;
      script.onload = () => resolve();
      script.onerror = (error) => reject(error);
      document.head.appendChild(script);
    });

    return GoogleMapsLoaderService.promise;
  }

  isLoaded(): boolean {
    return typeof google !== 'undefined' && typeof (google as any).maps !== 'undefined';
  }
}

