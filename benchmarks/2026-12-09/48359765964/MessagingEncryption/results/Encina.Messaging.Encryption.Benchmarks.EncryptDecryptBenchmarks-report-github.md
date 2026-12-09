```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.51GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.19 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method          | Job        | IterationCount | LaunchCount | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|---------------- |----------- |--------------- |------------ |---------:|----------:|----------:|------:|--------:|--------:|-------:|----------:|------------:|
| Encrypt_Medium  | Job-YFEFPZ | 10             | Default     | 2.398 μs | 0.0191 μs | 0.0114 μs |  1.08 |    0.01 |  0.2174 |      - |    3656 B |        5.19 |
| Encrypt_Large   | Job-YFEFPZ | 10             | Default     | 8.257 μs | 0.0245 μs | 0.0146 μs |  3.72 |    0.02 | 11.7645 |      - |  197195 B |      280.11 |
| Decrypt_Medium  | Job-YFEFPZ | 10             | Default     | 1.573 μs | 0.0166 μs | 0.0099 μs |  0.71 |    0.01 |  0.1411 |      - |    2384 B |        3.39 |
| Decrypt_Large   | Job-YFEFPZ | 10             | Default     | 6.218 μs | 0.0356 μs | 0.0235 μs |  2.80 |    0.01 |  7.8430 | 0.9766 |  131410 B |      186.66 |
| Decrypt_Short   | Job-YFEFPZ | 10             | Default     | 1.438 μs | 0.0111 μs | 0.0066 μs |  0.65 |    0.00 |  0.0248 |      - |     416 B |        0.59 |
| Encrypt_Short   | Job-YFEFPZ | 10             | Default     | 2.220 μs | 0.0154 μs | 0.0092 μs |  1.00 |    0.00 |  0.0420 |      - |     704 B |        1.00 |
| Roundtrip_Short | Job-YFEFPZ | 10             | Default     | 3.706 μs | 0.0425 μs | 0.0253 μs |  1.67 |    0.01 |  0.0648 |      - |    1120 B |        1.59 |
|                 |            |                |             |          |           |           |       |         |         |        |           |             |
| Encrypt_Medium  | ShortRun   | 3              | 1           | 2.408 μs | 0.3493 μs | 0.0191 μs |  1.07 |    0.03 |  0.2174 |      - |    3656 B |        5.19 |
| Encrypt_Large   | ShortRun   | 3              | 1           | 8.257 μs | 0.1549 μs | 0.0085 μs |  3.66 |    0.10 | 11.7645 |      - |  197195 B |      280.11 |
| Decrypt_Medium  | ShortRun   | 3              | 1           | 1.572 μs | 0.0417 μs | 0.0023 μs |  0.70 |    0.02 |  0.1411 |      - |    2384 B |        3.39 |
| Decrypt_Large   | ShortRun   | 3              | 1           | 6.251 μs | 0.0961 μs | 0.0053 μs |  2.77 |    0.08 |  7.8430 | 0.9766 |  131410 B |      186.66 |
| Decrypt_Short   | ShortRun   | 3              | 1           | 1.443 μs | 0.1291 μs | 0.0071 μs |  0.64 |    0.02 |  0.0248 |      - |     416 B |        0.59 |
| Encrypt_Short   | ShortRun   | 3              | 1           | 2.259 μs | 1.3527 μs | 0.0741 μs |  1.00 |    0.00 |  0.0420 |      - |     704 B |        1.00 |
| Roundtrip_Short | ShortRun   | 3              | 1           | 3.715 μs | 0.3788 μs | 0.0208 μs |  1.65 |    0.05 |  0.0648 |      - |    1120 B |        1.59 |
