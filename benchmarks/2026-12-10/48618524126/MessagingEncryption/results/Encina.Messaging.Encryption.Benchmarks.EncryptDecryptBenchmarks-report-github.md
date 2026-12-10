```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.67 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method          | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|---------------- |----------- |--------------- |------------ |----------:|----------:|----------:|------:|--------:|--------:|-------:|----------:|------------:|
| Encrypt_Medium  | Job-YFEFPZ | 10             | Default     |  3.460 μs | 0.0765 μs | 0.0506 μs |  1.14 |    0.02 |  0.2174 |      - |    3656 B |        5.19 |
| Encrypt_Large   | Job-YFEFPZ | 10             | Default     | 15.876 μs | 0.2642 μs | 0.1748 μs |  5.24 |    0.07 | 11.7493 |      - |  197195 B |      280.11 |
| Decrypt_Medium  | Job-YFEFPZ | 10             | Default     |  2.287 μs | 0.0334 μs | 0.0221 μs |  0.75 |    0.01 |  0.1411 |      - |    2384 B |        3.39 |
| Decrypt_Large   | Job-YFEFPZ | 10             | Default     | 12.352 μs | 0.2390 μs | 0.1581 μs |  4.07 |    0.06 |  7.8430 | 0.9766 |  131410 B |      186.66 |
| Decrypt_Short   | Job-YFEFPZ | 10             | Default     |  1.907 μs | 0.0139 μs | 0.0092 μs |  0.63 |    0.01 |  0.0248 |      - |     416 B |        0.59 |
| Encrypt_Short   | Job-YFEFPZ | 10             | Default     |  3.031 μs | 0.0432 μs | 0.0286 μs |  1.00 |    0.00 |  0.0420 |      - |     704 B |        1.00 |
| Roundtrip_Short | Job-YFEFPZ | 10             | Default     |  5.020 μs | 0.0197 μs | 0.0103 μs |  1.66 |    0.02 |  0.0610 |      - |    1120 B |        1.59 |
|                 |            |                |             |           |           |           |       |         |         |        |           |             |
| Encrypt_Medium  | ShortRun   | 3              | 1           |  3.405 μs | 0.5051 μs | 0.0277 μs |  1.13 |    0.01 |  0.2174 |      - |    3656 B |        5.19 |
| Encrypt_Large   | ShortRun   | 3              | 1           | 15.932 μs | 1.5868 μs | 0.0870 μs |  5.26 |    0.06 | 11.7493 |      - |  197195 B |      280.11 |
| Decrypt_Medium  | ShortRun   | 3              | 1           |  2.278 μs | 0.1047 μs | 0.0057 μs |  0.75 |    0.01 |  0.1411 |      - |    2384 B |        3.39 |
| Decrypt_Large   | ShortRun   | 3              | 1           | 12.590 μs | 0.1637 μs | 0.0090 μs |  4.16 |    0.04 |  7.8430 | 0.9766 |  131410 B |      186.66 |
| Decrypt_Short   | ShortRun   | 3              | 1           |  2.133 μs | 0.0568 μs | 0.0031 μs |  0.70 |    0.01 |  0.0229 |      - |     416 B |        0.59 |
| Encrypt_Short   | ShortRun   | 3              | 1           |  3.027 μs | 0.6489 μs | 0.0356 μs |  1.00 |    0.00 |  0.0420 |      - |     704 B |        1.00 |
| Roundtrip_Short | ShortRun   | 3              | 1           |  5.070 μs | 0.2630 μs | 0.0144 μs |  1.68 |    0.02 |  0.0610 |      - |    1120 B |        1.59 |
