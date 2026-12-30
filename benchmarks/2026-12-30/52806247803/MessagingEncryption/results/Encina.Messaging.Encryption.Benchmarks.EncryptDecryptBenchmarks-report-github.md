```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.92 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method          | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0    | Allocated | Alloc Ratio |
|---------------- |----------- |--------------- |------------ |----------:|----------:|----------:|------:|--------:|--------:|----------:|------------:|
| Encrypt_Medium  | Job-YFEFPZ | 10             | Default     |  5.921 μs | 0.0502 μs | 0.0332 μs |  1.04 |    0.01 |  0.2518 |   4.19 KB |        3.21 |
| Encrypt_Large   | Job-YFEFPZ | 10             | Default     | 18.663 μs | 0.1906 μs | 0.1261 μs |  3.28 |    0.03 | 11.7493 | 193.19 KB |      148.07 |
| Decrypt_Medium  | Job-YFEFPZ | 10             | Default     |  5.135 μs | 0.0243 μs | 0.0160 μs |  0.90 |    0.01 |  0.1755 |   2.95 KB |        2.26 |
| Decrypt_Large   | Job-YFEFPZ | 10             | Default     | 14.637 μs | 0.2489 μs | 0.1481 μs |  2.58 |    0.03 |  7.8735 | 128.95 KB |       98.83 |
| Decrypt_Short   | Job-YFEFPZ | 10             | Default     |  4.536 μs | 0.0248 μs | 0.0164 μs |  0.80 |    0.01 |  0.0610 |   1.02 KB |        0.78 |
| Encrypt_Short   | Job-YFEFPZ | 10             | Default     |  5.683 μs | 0.0598 μs | 0.0396 μs |  1.00 |    0.00 |  0.0763 |    1.3 KB |        1.00 |
| Roundtrip_Short | Job-YFEFPZ | 10             | Default     | 10.922 μs | 0.0933 μs | 0.0617 μs |  1.92 |    0.02 |  0.1373 |   2.33 KB |        1.78 |
|                 |            |                |             |           |           |           |       |         |         |           |             |
| Encrypt_Medium  | ShortRun   | 3              | 1           |  6.224 μs | 1.0845 μs | 0.0594 μs |  1.11 |    0.01 |  0.2518 |   4.19 KB |        3.21 |
| Encrypt_Large   | ShortRun   | 3              | 1           | 18.072 μs | 1.7958 μs | 0.0984 μs |  3.23 |    0.02 | 11.7493 | 193.19 KB |      148.07 |
| Decrypt_Medium  | ShortRun   | 3              | 1           |  4.867 μs | 0.3675 μs | 0.0201 μs |  0.87 |    0.01 |  0.1755 |   2.95 KB |        2.26 |
| Decrypt_Large   | ShortRun   | 3              | 1           | 14.848 μs | 3.4777 μs | 0.1906 μs |  2.65 |    0.03 |  7.8735 | 128.95 KB |       98.83 |
| Decrypt_Short   | ShortRun   | 3              | 1           |  4.479 μs | 0.1215 μs | 0.0067 μs |  0.80 |    0.00 |  0.0610 |   1.02 KB |        0.78 |
| Encrypt_Short   | ShortRun   | 3              | 1           |  5.596 μs | 0.6387 μs | 0.0350 μs |  1.00 |    0.00 |  0.0763 |    1.3 KB |        1.00 |
| Roundtrip_Short | ShortRun   | 3              | 1           | 10.863 μs | 0.2830 μs | 0.0155 μs |  1.94 |    0.01 |  0.1373 |   2.33 KB |        1.78 |
