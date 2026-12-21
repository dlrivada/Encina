```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.74GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.56 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

WarmupCount=3  

```
| Method          | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|---------------- |----------- |--------------- |------------ |----------:|----------:|----------:|------:|--------:|--------:|-------:|----------:|------------:|
| Encrypt_Medium  | Job-YFEFPZ | 10             | Default     |  4.309 μs | 0.0797 μs | 0.0527 μs |  1.14 |    0.01 |  0.2136 |      - |    3656 B |        5.19 |
| Encrypt_Large   | Job-YFEFPZ | 10             | Default     | 29.838 μs | 0.4114 μs | 0.2152 μs |  7.87 |    0.07 | 11.7493 |      - |  197195 B |      280.11 |
| Decrypt_Medium  | Job-YFEFPZ | 10             | Default     |  3.221 μs | 0.1018 μs | 0.0673 μs |  0.85 |    0.02 |  0.1411 |      - |    2384 B |        3.39 |
| Decrypt_Large   | Job-YFEFPZ | 10             | Default     | 26.099 μs | 1.8577 μs | 1.2288 μs |  6.89 |    0.31 |  7.8430 | 0.9766 |  131410 B |      186.66 |
| Decrypt_Short   | Job-YFEFPZ | 10             | Default     |  2.499 μs | 0.0187 μs | 0.0124 μs |  0.66 |    0.00 |  0.0229 |      - |     416 B |        0.59 |
| Encrypt_Short   | Job-YFEFPZ | 10             | Default     |  3.790 μs | 0.0322 μs | 0.0213 μs |  1.00 |    0.00 |  0.0420 |      - |     704 B |        1.00 |
| Roundtrip_Short | Job-YFEFPZ | 10             | Default     |  6.978 μs | 0.0408 μs | 0.0270 μs |  1.84 |    0.01 |  0.0610 |      - |    1120 B |        1.59 |
|                 |            |                |             |           |           |           |       |         |         |        |           |             |
| Encrypt_Medium  | ShortRun   | 3              | 1           |  4.400 μs | 0.1121 μs | 0.0061 μs |  1.09 |    0.01 |  0.2136 |      - |    3656 B |        5.19 |
| Encrypt_Large   | ShortRun   | 3              | 1           | 29.608 μs | 8.3239 μs | 0.4563 μs |  7.34 |    0.11 | 11.7493 |      - |  197195 B |      280.11 |
| Decrypt_Medium  | ShortRun   | 3              | 1           |  3.097 μs | 0.3557 μs | 0.0195 μs |  0.77 |    0.01 |  0.1411 |      - |    2384 B |        3.39 |
| Decrypt_Large   | ShortRun   | 3              | 1           | 24.811 μs | 4.2296 μs | 0.2318 μs |  6.15 |    0.06 |  7.8430 | 0.9766 |  131410 B |      186.66 |
| Decrypt_Short   | ShortRun   | 3              | 1           |  2.740 μs | 0.0030 μs | 0.0002 μs |  0.68 |    0.00 |  0.0229 |      - |     416 B |        0.59 |
| Encrypt_Short   | ShortRun   | 3              | 1           |  4.032 μs | 0.5450 μs | 0.0299 μs |  1.00 |    0.00 |  0.0381 |      - |     704 B |        1.00 |
| Roundtrip_Short | ShortRun   | 3              | 1           |  6.392 μs | 0.1807 μs | 0.0099 μs |  1.59 |    0.01 |  0.0610 |      - |    1120 B |        1.59 |
