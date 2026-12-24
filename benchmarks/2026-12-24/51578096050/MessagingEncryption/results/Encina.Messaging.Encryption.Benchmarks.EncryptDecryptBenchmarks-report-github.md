```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.91 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method          | Job        | IterationCount | LaunchCount | Mean      | Error      | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|---------------- |----------- |--------------- |------------ |----------:|-----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| Encrypt_Medium  | Job-YFEFPZ | 10             | Default     |  2.643 μs |  0.0138 μs | 0.0091 μs |  1.23 |    0.00 | 0.0420 |      - |    3656 B |        5.19 |
| Encrypt_Large   | Job-YFEFPZ | 10             | Default     | 16.697 μs |  0.0378 μs | 0.0225 μs |  7.75 |    0.02 | 2.3499 | 0.5188 |  197193 B |      280.10 |
| Decrypt_Medium  | Job-YFEFPZ | 10             | Default     |  1.741 μs |  0.0206 μs | 0.0136 μs |  0.81 |    0.01 | 0.0267 |      - |    2384 B |        3.39 |
| Decrypt_Large   | Job-YFEFPZ | 10             | Default     | 12.630 μs |  0.5771 μs | 0.3434 μs |  5.87 |    0.15 | 1.5564 |      - |  131408 B |      186.66 |
| Decrypt_Short   | Job-YFEFPZ | 10             | Default     |  1.466 μs |  0.0025 μs | 0.0017 μs |  0.68 |    0.00 | 0.0038 |      - |     416 B |        0.59 |
| Encrypt_Short   | Job-YFEFPZ | 10             | Default     |  2.153 μs |  0.0080 μs | 0.0047 μs |  1.00 |    0.00 | 0.0076 |      - |     704 B |        1.00 |
| Roundtrip_Short | Job-YFEFPZ | 10             | Default     |  3.741 μs |  0.0111 μs | 0.0073 μs |  1.74 |    0.00 | 0.0114 |      - |    1120 B |        1.59 |
|                 |            |                |             |           |            |           |       |         |        |        |           |             |
| Encrypt_Medium  | ShortRun   | 3              | 1           |  2.656 μs |  0.0763 μs | 0.0042 μs |  1.24 |    0.00 | 0.0420 |      - |    3656 B |        5.19 |
| Encrypt_Large   | ShortRun   | 3              | 1           | 17.391 μs |  5.0153 μs | 0.2749 μs |  8.15 |    0.11 | 2.3499 | 0.5188 |  197193 B |      280.10 |
| Decrypt_Medium  | ShortRun   | 3              | 1           |  1.784 μs |  0.0452 μs | 0.0025 μs |  0.84 |    0.00 | 0.0267 |      - |    2384 B |        3.39 |
| Decrypt_Large   | ShortRun   | 3              | 1           | 13.782 μs | 11.9691 μs | 0.6561 μs |  6.46 |    0.27 | 1.5564 |      - |  131408 B |      186.66 |
| Decrypt_Short   | ShortRun   | 3              | 1           |  1.456 μs |  0.1634 μs | 0.0090 μs |  0.68 |    0.00 | 0.0038 |      - |     416 B |        0.59 |
| Encrypt_Short   | ShortRun   | 3              | 1           |  2.135 μs |  0.0936 μs | 0.0051 μs |  1.00 |    0.00 | 0.0076 |      - |     704 B |        1.00 |
| Roundtrip_Short | ShortRun   | 3              | 1           |  3.756 μs |  0.0653 μs | 0.0036 μs |  1.76 |    0.00 | 0.0114 |      - |    1120 B |        1.59 |
