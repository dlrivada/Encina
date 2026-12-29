```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.35GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.58 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method          | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|---------------- |----------- |--------------- |------------ |----------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| Encrypt_Medium  | Job-YFEFPZ | 10             | Default     |  5.045 μs | 0.0092 μs | 0.0048 μs |  1.09 |    0.00 | 0.0458 |      - |   4.19 KB |        3.21 |
| Encrypt_Large   | Job-YFEFPZ | 10             | Default     | 19.918 μs | 0.4462 μs | 0.2951 μs |  4.32 |    0.06 | 2.3499 |      - | 193.19 KB |      148.07 |
| Decrypt_Medium  | Job-YFEFPZ | 10             | Default     |  4.104 μs | 0.0164 μs | 0.0108 μs |  0.89 |    0.00 | 0.0305 |      - |   2.95 KB |        2.26 |
| Decrypt_Large   | Job-YFEFPZ | 10             | Default     | 16.386 μs | 0.8650 μs | 0.5147 μs |  3.55 |    0.11 | 1.5564 | 0.1831 | 128.95 KB |       98.83 |
| Decrypt_Short   | Job-YFEFPZ | 10             | Default     |  3.777 μs | 0.0195 μs | 0.0129 μs |  0.82 |    0.00 | 0.0114 |      - |   1.02 KB |        0.78 |
| Encrypt_Short   | Job-YFEFPZ | 10             | Default     |  4.610 μs | 0.0278 μs | 0.0184 μs |  1.00 |    0.00 | 0.0153 |      - |    1.3 KB |        1.00 |
| Roundtrip_Short | Job-YFEFPZ | 10             | Default     |  8.408 μs | 0.0445 μs | 0.0265 μs |  1.82 |    0.01 | 0.0153 |      - |   2.33 KB |        1.78 |
|                 |            |                |             |           |           |           |       |         |        |        |           |             |
| Encrypt_Medium  | ShortRun   | 3              | 1           |  5.124 μs | 0.5091 μs | 0.0279 μs |  1.11 |    0.01 | 0.0458 |      - |   4.19 KB |        3.21 |
| Encrypt_Large   | ShortRun   | 3              | 1           | 19.978 μs | 1.5102 μs | 0.0828 μs |  4.33 |    0.02 | 2.3499 |      - | 193.19 KB |      148.07 |
| Decrypt_Medium  | ShortRun   | 3              | 1           |  4.181 μs | 0.2461 μs | 0.0135 μs |  0.91 |    0.00 | 0.0305 |      - |   2.95 KB |        2.26 |
| Decrypt_Large   | ShortRun   | 3              | 1           | 15.683 μs | 4.1301 μs | 0.2264 μs |  3.40 |    0.04 | 1.5564 | 0.1831 | 128.95 KB |       98.83 |
| Decrypt_Short   | ShortRun   | 3              | 1           |  3.754 μs | 0.1322 μs | 0.0072 μs |  0.81 |    0.00 | 0.0114 |      - |   1.02 KB |        0.78 |
| Encrypt_Short   | ShortRun   | 3              | 1           |  4.615 μs | 0.0475 μs | 0.0026 μs |  1.00 |    0.00 | 0.0153 |      - |    1.3 KB |        1.00 |
| Roundtrip_Short | ShortRun   | 3              | 1           |  8.550 μs | 0.3004 μs | 0.0165 μs |  1.85 |    0.00 | 0.0153 |      - |   2.33 KB |        1.78 |
