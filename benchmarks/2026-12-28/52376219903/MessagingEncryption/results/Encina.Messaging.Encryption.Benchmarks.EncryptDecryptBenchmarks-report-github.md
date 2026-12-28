```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.11 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

WarmupCount=3  

```
| Method          | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0    | Allocated | Alloc Ratio |
|---------------- |----------- |--------------- |------------ |----------:|----------:|----------:|------:|--------:|--------:|----------:|------------:|
| Encrypt_Medium  | Job-YFEFPZ | 10             | Default     |  7.962 μs | 0.0423 μs | 0.0252 μs |  1.05 |    0.00 |  0.2441 |   4.19 KB |        3.21 |
| Encrypt_Large   | Job-YFEFPZ | 10             | Default     | 37.602 μs | 1.3253 μs | 0.8766 μs |  4.98 |    0.11 | 11.7188 | 193.19 KB |      148.07 |
| Decrypt_Medium  | Job-YFEFPZ | 10             | Default     |  6.516 μs | 0.0514 μs | 0.0340 μs |  0.86 |    0.00 |  0.1755 |   2.95 KB |        2.26 |
| Decrypt_Large   | Job-YFEFPZ | 10             | Default     | 32.416 μs | 1.4901 μs | 0.9856 μs |  4.29 |    0.12 |  7.8735 | 128.95 KB |       98.83 |
| Decrypt_Short   | Job-YFEFPZ | 10             | Default     |  6.066 μs | 0.0711 μs | 0.0423 μs |  0.80 |    0.01 |  0.0610 |   1.02 KB |        0.78 |
| Encrypt_Short   | Job-YFEFPZ | 10             | Default     |  7.557 μs | 0.0318 μs | 0.0210 μs |  1.00 |    0.00 |  0.0763 |    1.3 KB |        1.00 |
| Roundtrip_Short | Job-YFEFPZ | 10             | Default     | 14.164 μs | 0.2252 μs | 0.1489 μs |  1.87 |    0.02 |  0.1373 |   2.33 KB |        1.78 |
|                 |            |                |             |           |           |           |       |         |         |           |             |
| Encrypt_Medium  | ShortRun   | 3              | 1           |  8.043 μs | 0.1605 μs | 0.0088 μs |  1.08 |    0.00 |  0.2441 |   4.19 KB |        3.21 |
| Encrypt_Large   | ShortRun   | 3              | 1           | 39.464 μs | 7.9067 μs | 0.4334 μs |  5.32 |    0.05 | 11.7188 | 193.19 KB |      148.07 |
| Decrypt_Medium  | ShortRun   | 3              | 1           |  6.691 μs | 0.1870 μs | 0.0102 μs |  0.90 |    0.00 |  0.1755 |   2.95 KB |        2.26 |
| Decrypt_Large   | ShortRun   | 3              | 1           | 32.528 μs | 9.6262 μs | 0.5276 μs |  4.38 |    0.06 |  7.8735 | 128.95 KB |       98.83 |
| Decrypt_Short   | ShortRun   | 3              | 1           |  6.077 μs | 0.4493 μs | 0.0246 μs |  0.82 |    0.00 |  0.0610 |   1.02 KB |        0.78 |
| Encrypt_Short   | ShortRun   | 3              | 1           |  7.423 μs | 0.3329 μs | 0.0182 μs |  1.00 |    0.00 |  0.0763 |    1.3 KB |        1.00 |
| Roundtrip_Short | ShortRun   | 3              | 1           | 13.997 μs | 3.0120 μs | 0.1651 μs |  1.89 |    0.02 |  0.1373 |   2.33 KB |        1.78 |
