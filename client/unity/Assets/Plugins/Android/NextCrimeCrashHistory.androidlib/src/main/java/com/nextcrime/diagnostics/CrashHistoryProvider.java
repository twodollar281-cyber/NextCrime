package com.nextcrime.diagnostics;
import android.content.ContentProvider;
import android.content.ContentValues;
import android.database.Cursor;
import android.net.Uri;

/** Executes before the launcher Activity and Unity runtime. */
public final class CrashHistoryProvider extends ContentProvider {
    @Override public boolean onCreate() {
        if (getContext() != null) CrashHistory.capturePreviousCrash(getContext());
        return true;
    }
    @Override public Cursor query(Uri uri, String[] projection, String selection, String[] args, String sortOrder) { return null; }
    @Override public String getType(Uri uri) { return null; }
    @Override public Uri insert(Uri uri, ContentValues values) { return null; }
    @Override public int delete(Uri uri, String selection, String[] args) { return 0; }
    @Override public int update(Uri uri, ContentValues values, String selection, String[] args) { return 0; }
}