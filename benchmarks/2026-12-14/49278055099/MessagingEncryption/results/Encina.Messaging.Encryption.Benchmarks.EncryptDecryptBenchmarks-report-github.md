```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.71 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

WarmupCount=3  

```
| Method          | Job        | IterationCount | LaunchCount | Mean      | Error      | StdDev    | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|---------------- |----------- |--------------- |------------ |----------:|-----------:|----------:|------:|--------:|--------:|-------:|----------:|------------:|
| Encrypt_Medium  | Job-YFEFPZ | 10             | Default     |  4.434 μs |  0.0558 μs | 0.0369 μs |  1.15 |    0.01 |  0.2136 |      - |    3656 B |        5.19 |
| Encrypt_Large   | Job-YFEFPZ | 10             | Default     | 31.097 μs |  0.6608 μs | 0.3456 μs |  8.09 |    0.09 | 11.7188 |      - |  197195 B |      280.11 |
| Decrypt_Medium  | Job-YFEFPZ | 10             | Default     |  3.057 μs |  0.0175 μs | 0.0104 μs |  0.79 |    0.00 |  0.1411 |      - |    2384 B |        3.39 |
| Decrypt_Large   | Job-YFEFPZ | 10             | Default     | 26.857 μs |  0.8027 μs | 0.5309 μs |  6.98 |    0.13 |  7.8430 | 0.9766 |  131410 B |      186.66 |
| Decrypt_Short   | Job-YFEFPZ | 10             | Default     |  2.780 μs |  0.0043 μs | 0.0028 μs |  0.72 |    0.00 |  0.0229 |      - |     416 B |        0.59 |
| Encrypt_Short   | Job-YFEFPZ | 10             | Default     |  3.846 μs |  0.0173 μs | 0.0103 μs |  1.00 |    0.00 |  0.0381 |      - |     704 B |        1.00 |
| Roundtrip_Short | Job-YFEFPZ | 10             | Default     |  6.518 μs |  0.0180 μs | 0.0107 μs |  1.69 |    0.01 |  0.0610 |      - |    1120 B |        1.59 |
|                 |            |                |             |           |            |           |       |         |         |        |           |             |
| Encrypt_Medium  | ShortRun   | 3              | 1           |  4.432 μs |  0.8115 μs | 0.0445 μs |  1.16 |    0.01 |  0.2136 |      - |    3656 B |        5.19 |
| Encrypt_Large   | ShortRun   | 3              | 1           | 32.765 μs | 10.5616 μs | 0.5789 μs |  8.55 |    0.13 | 11.7188 |      - |  197195 B |      280.11 |
| Decrypt_Medium  | ShortRun   | 3              | 1           |  3.238 μs |  0.3788 μs | 0.0208 μs |  0.84 |    0.00 |  0.1411 |      - |    2384 B |        3.39 |
| Decrypt_Large   | ShortRun   | 3              | 1           | 26.076 μs |  7.4335 μs | 0.4075 μs |  6.80 |    0.09 |  7.8430 | 0.9766 |  131410 B |      186.66 |
| Decrypt_Short   | ShortRun   | 3              | 1           |  2.538 μs |  0.2763 μs | 0.0151 μs |  0.66 |    0.00 |  0.0229 |      - |     416 B |        0.59 |
| Encrypt_Short   | ShortRun   | 3              | 1           |  3.832 μs |  0.0609 μs | 0.0033 μs |  1.00 |    0.00 |  0.0381 |      - |     704 B |        1.00 |
| Roundtrip_Short | ShortRun   | 3              | 1           |  6.634 μs |  0.3539 μs | 0.0194 μs |  1.73 |    0.00 |  0.0610 |      - |    1120 B |        1.59 |
