```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.63GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.21 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

WarmupCount=3  

```
| Method          | Job        | IterationCount | LaunchCount | Mean      | Error      | StdDev    | Ratio | RatioSD | Gen0    | Allocated | Alloc Ratio |
|---------------- |----------- |--------------- |------------ |----------:|-----------:|----------:|------:|--------:|--------:|----------:|------------:|
| Encrypt_Medium  | Job-YFEFPZ | 10             | Default     |  8.262 μs |  0.1630 μs | 0.0970 μs |  1.04 |    0.01 |  0.2441 |   4.19 KB |        3.21 |
| Encrypt_Large   | Job-YFEFPZ | 10             | Default     | 36.638 μs |  1.2628 μs | 0.8353 μs |  4.60 |    0.10 | 11.7188 | 193.19 KB |      148.07 |
| Decrypt_Medium  | Job-YFEFPZ | 10             | Default     |  6.593 μs |  0.0729 μs | 0.0482 μs |  0.83 |    0.01 |  0.1755 |   2.95 KB |        2.26 |
| Decrypt_Large   | Job-YFEFPZ | 10             | Default     | 29.486 μs |  0.5724 μs | 0.3406 μs |  3.70 |    0.04 |  7.8735 | 128.95 KB |       98.83 |
| Decrypt_Short   | Job-YFEFPZ | 10             | Default     |  6.048 μs |  0.0406 μs | 0.0241 μs |  0.76 |    0.00 |  0.0610 |   1.02 KB |        0.78 |
| Encrypt_Short   | Job-YFEFPZ | 10             | Default     |  7.963 μs |  0.0150 μs | 0.0089 μs |  1.00 |    0.00 |  0.0763 |    1.3 KB |        1.00 |
| Roundtrip_Short | Job-YFEFPZ | 10             | Default     | 14.721 μs |  0.1261 μs | 0.0834 μs |  1.85 |    0.01 |  0.1373 |   2.33 KB |        1.78 |
|                 |            |                |             |           |            |           |       |         |         |           |             |
| Encrypt_Medium  | ShortRun   | 3              | 1           |  8.390 μs |  1.6761 μs | 0.0919 μs |  1.08 |    0.01 |  0.2441 |   4.19 KB |        3.21 |
| Encrypt_Large   | ShortRun   | 3              | 1           | 35.910 μs |  6.3476 μs | 0.3479 μs |  4.62 |    0.04 | 11.7188 | 193.19 KB |      148.07 |
| Decrypt_Medium  | ShortRun   | 3              | 1           |  6.920 μs |  1.4013 μs | 0.0768 μs |  0.89 |    0.01 |  0.1755 |   2.95 KB |        2.26 |
| Decrypt_Large   | ShortRun   | 3              | 1           | 30.376 μs | 12.8415 μs | 0.7039 μs |  3.91 |    0.08 |  7.8735 | 128.95 KB |       98.83 |
| Decrypt_Short   | ShortRun   | 3              | 1           |  6.568 μs |  0.5850 μs | 0.0321 μs |  0.84 |    0.00 |  0.0610 |   1.02 KB |        0.78 |
| Encrypt_Short   | ShortRun   | 3              | 1           |  7.776 μs |  0.5589 μs | 0.0306 μs |  1.00 |    0.00 |  0.0763 |    1.3 KB |        1.00 |
| Roundtrip_Short | ShortRun   | 3              | 1           | 14.200 μs |  1.9514 μs | 0.1070 μs |  1.83 |    0.01 |  0.1373 |   2.33 KB |        1.78 |
