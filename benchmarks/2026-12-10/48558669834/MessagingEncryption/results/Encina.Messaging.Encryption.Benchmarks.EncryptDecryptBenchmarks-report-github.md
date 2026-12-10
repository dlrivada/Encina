```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.73 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

WarmupCount=3  

```
| Method          | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|---------------- |----------- |--------------- |------------ |----------:|----------:|----------:|------:|--------:|--------:|-------:|----------:|------------:|
| Encrypt_Medium  | Job-YFEFPZ | 10             | Default     |  4.644 μs | 0.0642 μs | 0.0424 μs |  1.14 |    0.01 |  0.2136 |      - |    3656 B |        5.19 |
| Encrypt_Large   | Job-YFEFPZ | 10             | Default     | 30.844 μs | 1.1127 μs | 0.7360 μs |  7.60 |    0.17 | 11.7188 |      - |  197195 B |      280.11 |
| Decrypt_Medium  | Job-YFEFPZ | 10             | Default     |  2.904 μs | 0.0427 μs | 0.0254 μs |  0.72 |    0.01 |  0.1411 |      - |    2384 B |        3.39 |
| Decrypt_Large   | Job-YFEFPZ | 10             | Default     | 25.134 μs | 0.4577 μs | 0.3028 μs |  6.19 |    0.07 |  7.8430 | 0.9766 |  131410 B |      186.66 |
| Decrypt_Short   | Job-YFEFPZ | 10             | Default     |  2.730 μs | 0.0217 μs | 0.0143 μs |  0.67 |    0.00 |  0.0229 |      - |     416 B |        0.59 |
| Encrypt_Short   | Job-YFEFPZ | 10             | Default     |  4.060 μs | 0.0134 μs | 0.0089 μs |  1.00 |    0.00 |  0.0381 |      - |     704 B |        1.00 |
| Roundtrip_Short | Job-YFEFPZ | 10             | Default     |  6.960 μs | 0.0210 μs | 0.0110 μs |  1.71 |    0.00 |  0.0610 |      - |    1120 B |        1.59 |
|                 |            |                |             |           |           |           |       |         |         |        |           |             |
| Encrypt_Medium  | ShortRun   | 3              | 1           |  4.163 μs | 0.4315 μs | 0.0237 μs |  1.12 |    0.01 |  0.2136 |      - |    3656 B |        5.19 |
| Encrypt_Large   | ShortRun   | 3              | 1           | 30.724 μs | 1.1371 μs | 0.0623 μs |  8.24 |    0.02 | 11.7493 |      - |  197195 B |      280.11 |
| Decrypt_Medium  | ShortRun   | 3              | 1           |  2.908 μs | 0.3316 μs | 0.0182 μs |  0.78 |    0.00 |  0.1411 |      - |    2384 B |        3.39 |
| Decrypt_Large   | ShortRun   | 3              | 1           | 25.488 μs | 5.4390 μs | 0.2981 μs |  6.84 |    0.07 |  7.8430 | 0.9766 |  131410 B |      186.66 |
| Decrypt_Short   | ShortRun   | 3              | 1           |  2.587 μs | 0.6493 μs | 0.0356 μs |  0.69 |    0.01 |  0.0229 |      - |     416 B |        0.59 |
| Encrypt_Short   | ShortRun   | 3              | 1           |  3.727 μs | 0.1331 μs | 0.0073 μs |  1.00 |    0.00 |  0.0420 |      - |     704 B |        1.00 |
| Roundtrip_Short | ShortRun   | 3              | 1           |  6.412 μs | 0.4364 μs | 0.0239 μs |  1.72 |    0.01 |  0.0610 |      - |    1120 B |        1.59 |
