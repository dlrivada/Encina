```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.92 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method          | Job        | IterationCount | LaunchCount | Mean      | Error      | StdDev    | Ratio | RatioSD | Gen0    | Allocated | Alloc Ratio |
|---------------- |----------- |--------------- |------------ |----------:|-----------:|----------:|------:|--------:|--------:|----------:|------------:|
| Encrypt_Medium  | Job-YFEFPZ | 10             | Default     |  6.144 μs |  0.0175 μs | 0.0116 μs |  1.09 |    0.00 |  0.2518 |   4.19 KB |        3.21 |
| Encrypt_Large   | Job-YFEFPZ | 10             | Default     | 18.767 μs |  0.0924 μs | 0.0483 μs |  3.34 |    0.01 | 11.7493 | 193.19 KB |      148.07 |
| Decrypt_Medium  | Job-YFEFPZ | 10             | Default     |  4.932 μs |  0.0479 μs | 0.0317 μs |  0.88 |    0.01 |  0.1755 |   2.95 KB |        2.26 |
| Decrypt_Large   | Job-YFEFPZ | 10             | Default     | 15.612 μs |  0.5703 μs | 0.3772 μs |  2.77 |    0.06 |  7.8735 | 128.95 KB |       98.83 |
| Decrypt_Short   | Job-YFEFPZ | 10             | Default     |  4.546 μs |  0.0242 μs | 0.0144 μs |  0.81 |    0.00 |  0.0610 |   1.02 KB |        0.78 |
| Encrypt_Short   | Job-YFEFPZ | 10             | Default     |  5.627 μs |  0.0343 μs | 0.0204 μs |  1.00 |    0.00 |  0.0763 |    1.3 KB |        1.00 |
| Roundtrip_Short | Job-YFEFPZ | 10             | Default     | 10.817 μs |  0.0580 μs | 0.0345 μs |  1.92 |    0.01 |  0.1373 |   2.33 KB |        1.78 |
|                 |            |                |             |           |            |           |       |         |         |           |             |
| Encrypt_Medium  | ShortRun   | 3              | 1           |  6.126 μs |  0.5524 μs | 0.0303 μs |  1.02 |    0.01 |  0.2518 |   4.19 KB |        3.21 |
| Encrypt_Large   | ShortRun   | 3              | 1           | 19.949 μs | 15.7733 μs | 0.8646 μs |  3.31 |    0.13 | 11.7493 | 193.19 KB |      148.07 |
| Decrypt_Medium  | ShortRun   | 3              | 1           |  4.922 μs |  0.7429 μs | 0.0407 μs |  0.82 |    0.01 |  0.1755 |   2.95 KB |        2.26 |
| Decrypt_Large   | ShortRun   | 3              | 1           | 15.266 μs |  4.2447 μs | 0.2327 μs |  2.54 |    0.04 |  7.8735 | 128.95 KB |       98.83 |
| Decrypt_Short   | ShortRun   | 3              | 1           |  4.811 μs |  0.2274 μs | 0.0125 μs |  0.80 |    0.01 |  0.0610 |   1.02 KB |        0.78 |
| Encrypt_Short   | ShortRun   | 3              | 1           |  6.019 μs |  1.0460 μs | 0.0573 μs |  1.00 |    0.00 |  0.0763 |    1.3 KB |        1.00 |
| Roundtrip_Short | ShortRun   | 3              | 1           | 10.275 μs |  0.3047 μs | 0.0167 μs |  1.71 |    0.01 |  0.1373 |   2.33 KB |        1.78 |
