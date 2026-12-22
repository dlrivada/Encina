```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.79GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.26 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

WarmupCount=3  

```
| Method          | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|---------------- |----------- |--------------- |------------ |----------:|----------:|----------:|------:|--------:|--------:|-------:|----------:|------------:|
| Encrypt_Medium  | Job-YFEFPZ | 10             | Default     |  4.427 μs | 0.0408 μs | 0.0270 μs |  1.07 |    0.01 |  0.2136 |      - |    3656 B |        5.19 |
| Encrypt_Large   | Job-YFEFPZ | 10             | Default     | 32.676 μs | 0.5985 μs | 0.3959 μs |  7.90 |    0.10 | 11.7188 |      - |  197195 B |      280.11 |
| Decrypt_Medium  | Job-YFEFPZ | 10             | Default     |  3.020 μs | 0.0360 μs | 0.0238 μs |  0.73 |    0.01 |  0.1411 |      - |    2384 B |        3.39 |
| Decrypt_Large   | Job-YFEFPZ | 10             | Default     | 27.134 μs | 0.3436 μs | 0.2045 μs |  6.56 |    0.06 |  7.8430 | 0.9766 |  131410 B |      186.66 |
| Decrypt_Short   | Job-YFEFPZ | 10             | Default     |  2.588 μs | 0.0065 μs | 0.0034 μs |  0.63 |    0.00 |  0.0229 |      - |     416 B |        0.59 |
| Encrypt_Short   | Job-YFEFPZ | 10             | Default     |  4.134 μs | 0.0309 μs | 0.0204 μs |  1.00 |    0.00 |  0.0381 |      - |     704 B |        1.00 |
| Roundtrip_Short | Job-YFEFPZ | 10             | Default     |  6.659 μs | 0.0554 μs | 0.0330 μs |  1.61 |    0.01 |  0.0610 |      - |    1120 B |        1.59 |
|                 |            |                |             |           |           |           |       |         |         |        |           |             |
| Encrypt_Medium  | ShortRun   | 3              | 1           |  4.487 μs | 0.9449 μs | 0.0518 μs |  1.09 |    0.01 |  0.2136 |      - |    3656 B |        5.19 |
| Encrypt_Large   | ShortRun   | 3              | 1           | 32.895 μs | 0.2548 μs | 0.0140 μs |  7.98 |    0.02 | 11.7188 |      - |  197195 B |      280.11 |
| Decrypt_Medium  | ShortRun   | 3              | 1           |  3.079 μs | 0.9166 μs | 0.0502 μs |  0.75 |    0.01 |  0.1411 |      - |    2384 B |        3.39 |
| Decrypt_Large   | ShortRun   | 3              | 1           | 27.119 μs | 3.5627 μs | 0.1953 μs |  6.58 |    0.04 |  7.8430 | 0.9766 |  131410 B |      186.66 |
| Decrypt_Short   | ShortRun   | 3              | 1           |  2.822 μs | 0.2629 μs | 0.0144 μs |  0.68 |    0.00 |  0.0229 |      - |     416 B |        0.59 |
| Encrypt_Short   | ShortRun   | 3              | 1           |  4.125 μs | 0.2269 μs | 0.0124 μs |  1.00 |    0.00 |  0.0381 |      - |     704 B |        1.00 |
| Roundtrip_Short | ShortRun   | 3              | 1           |  7.129 μs | 0.5522 μs | 0.0303 μs |  1.73 |    0.01 |  0.0610 |      - |    1120 B |        1.59 |
