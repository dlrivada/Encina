```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.64GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.29 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method          | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|---------------- |----------- |--------------- |------------ |----------:|----------:|----------:|------:|--------:|--------:|-------:|----------:|------------:|
| Encrypt_Medium  | Job-YFEFPZ | 10             | Default     |  3.408 μs | 0.0488 μs | 0.0323 μs |  1.14 |    0.01 |  0.2174 |      - |    3656 B |        5.19 |
| Encrypt_Large   | Job-YFEFPZ | 10             | Default     | 15.626 μs | 0.2315 μs | 0.1211 μs |  5.24 |    0.04 | 11.7493 |      - |  197195 B |      280.11 |
| Decrypt_Medium  | Job-YFEFPZ | 10             | Default     |  2.208 μs | 0.0160 μs | 0.0095 μs |  0.74 |    0.00 |  0.1411 |      - |    2384 B |        3.39 |
| Decrypt_Large   | Job-YFEFPZ | 10             | Default     | 12.253 μs | 0.1563 μs | 0.0817 μs |  4.11 |    0.03 |  7.8430 | 0.9766 |  131410 B |      186.66 |
| Decrypt_Short   | Job-YFEFPZ | 10             | Default     |  2.099 μs | 0.0038 μs | 0.0025 μs |  0.70 |    0.00 |  0.0229 |      - |     416 B |        0.59 |
| Encrypt_Short   | Job-YFEFPZ | 10             | Default     |  2.985 μs | 0.0162 μs | 0.0096 μs |  1.00 |    0.00 |  0.0420 |      - |     704 B |        1.00 |
| Roundtrip_Short | Job-YFEFPZ | 10             | Default     |  5.463 μs | 0.0313 μs | 0.0207 μs |  1.83 |    0.01 |  0.0610 |      - |    1120 B |        1.59 |
|                 |            |                |             |           |           |           |       |         |         |        |           |             |
| Encrypt_Medium  | ShortRun   | 3              | 1           |  3.383 μs | 0.8333 μs | 0.0457 μs |  1.14 |    0.02 |  0.2174 |      - |    3656 B |        5.19 |
| Encrypt_Large   | ShortRun   | 3              | 1           | 15.631 μs | 2.4478 μs | 0.1342 μs |  5.26 |    0.08 | 11.7493 |      - |  197195 B |      280.11 |
| Decrypt_Medium  | ShortRun   | 3              | 1           |  2.445 μs | 0.1754 μs | 0.0096 μs |  0.82 |    0.01 |  0.1411 |      - |    2384 B |        3.39 |
| Decrypt_Large   | ShortRun   | 3              | 1           | 12.189 μs | 3.3518 μs | 0.1837 μs |  4.10 |    0.08 |  7.8430 | 0.9766 |  131410 B |      186.66 |
| Decrypt_Short   | ShortRun   | 3              | 1           |  1.906 μs | 0.0290 μs | 0.0016 μs |  0.64 |    0.01 |  0.0229 |      - |     416 B |        0.59 |
| Encrypt_Short   | ShortRun   | 3              | 1           |  2.973 μs | 0.8989 μs | 0.0493 μs |  1.00 |    0.00 |  0.0420 |      - |     704 B |        1.00 |
| Roundtrip_Short | ShortRun   | 3              | 1           |  5.417 μs | 0.2546 μs | 0.0140 μs |  1.82 |    0.03 |  0.0610 |      - |    1120 B |        1.59 |
