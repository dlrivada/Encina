```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.25GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.85 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method          | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0    | Allocated | Alloc Ratio |
|---------------- |----------- |--------------- |------------ |----------:|----------:|----------:|------:|--------:|--------:|----------:|------------:|
| Encrypt_Medium  | Job-YFEFPZ | 10             | Default     |  4.850 μs | 0.0749 μs | 0.0495 μs |  1.12 |    0.02 |  0.2518 |   4.19 KB |        3.21 |
| Encrypt_Large   | Job-YFEFPZ | 10             | Default     | 13.080 μs | 0.6361 μs | 0.4208 μs |  3.01 |    0.10 | 11.7645 | 193.19 KB |      148.07 |
| Decrypt_Medium  | Job-YFEFPZ | 10             | Default     |  3.864 μs | 0.0540 μs | 0.0282 μs |  0.89 |    0.01 |  0.1793 |   2.95 KB |        2.26 |
| Decrypt_Large   | Job-YFEFPZ | 10             | Default     |  9.945 μs | 0.3275 μs | 0.2166 μs |  2.29 |    0.06 |  7.8735 | 128.95 KB |       98.83 |
| Decrypt_Short   | Job-YFEFPZ | 10             | Default     |  3.519 μs | 0.1051 μs | 0.0625 μs |  0.81 |    0.02 |  0.0610 |   1.02 KB |        0.78 |
| Encrypt_Short   | Job-YFEFPZ | 10             | Default     |  4.349 μs | 0.1217 μs | 0.0636 μs |  1.00 |    0.00 |  0.0763 |    1.3 KB |        1.00 |
| Roundtrip_Short | Job-YFEFPZ | 10             | Default     |  8.030 μs | 0.1489 μs | 0.0779 μs |  1.85 |    0.03 |  0.1373 |   2.33 KB |        1.78 |
|                 |            |                |             |           |           |           |       |         |         |           |             |
| Encrypt_Medium  | ShortRun   | 3              | 1           |  4.745 μs | 0.8656 μs | 0.0474 μs |  1.07 |    0.01 |  0.2518 |   4.19 KB |        3.21 |
| Encrypt_Large   | ShortRun   | 3              | 1           | 12.506 μs | 5.5121 μs | 0.3021 μs |  2.82 |    0.06 | 11.7645 | 193.19 KB |      148.07 |
| Decrypt_Medium  | ShortRun   | 3              | 1           |  3.764 μs | 0.4210 μs | 0.0231 μs |  0.85 |    0.01 |  0.1793 |   2.95 KB |        2.26 |
| Decrypt_Large   | ShortRun   | 3              | 1           |  9.913 μs | 2.2940 μs | 0.1257 μs |  2.24 |    0.03 |  7.8735 | 128.95 KB |       98.83 |
| Decrypt_Short   | ShortRun   | 3              | 1           |  3.549 μs | 0.2323 μs | 0.0127 μs |  0.80 |    0.00 |  0.0610 |   1.02 KB |        0.78 |
| Encrypt_Short   | ShortRun   | 3              | 1           |  4.432 μs | 0.3774 μs | 0.0207 μs |  1.00 |    0.00 |  0.0763 |    1.3 KB |        1.00 |
| Roundtrip_Short | ShortRun   | 3              | 1           |  8.038 μs | 3.4326 μs | 0.1882 μs |  1.81 |    0.04 |  0.1373 |   2.33 KB |        1.78 |
