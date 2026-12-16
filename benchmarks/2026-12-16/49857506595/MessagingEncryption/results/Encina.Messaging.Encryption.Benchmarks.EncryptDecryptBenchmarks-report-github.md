```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.61 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method          | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|---------------- |----------- |--------------- |------------ |----------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| Encrypt_Medium  | Job-YFEFPZ | 10             | Default     |  2.651 μs | 0.0372 μs | 0.0246 μs |  1.25 |    0.01 | 0.0420 |      - |    3656 B |        5.19 |
| Encrypt_Large   | Job-YFEFPZ | 10             | Default     | 16.780 μs | 0.1081 μs | 0.0643 μs |  7.90 |    0.04 | 2.3499 | 0.5188 |  197193 B |      280.10 |
| Decrypt_Medium  | Job-YFEFPZ | 10             | Default     |  1.658 μs | 0.0320 μs | 0.0212 μs |  0.78 |    0.01 | 0.0267 |      - |    2384 B |        3.39 |
| Decrypt_Large   | Job-YFEFPZ | 10             | Default     | 11.765 μs | 0.1193 μs | 0.0789 μs |  5.54 |    0.04 | 1.5564 |      - |  131408 B |      186.66 |
| Decrypt_Short   | Job-YFEFPZ | 10             | Default     |  1.441 μs | 0.0049 μs | 0.0033 μs |  0.68 |    0.00 | 0.0038 |      - |     416 B |        0.59 |
| Encrypt_Short   | Job-YFEFPZ | 10             | Default     |  2.123 μs | 0.0098 μs | 0.0058 μs |  1.00 |    0.00 | 0.0076 |      - |     704 B |        1.00 |
| Roundtrip_Short | Job-YFEFPZ | 10             | Default     |  3.687 μs | 0.0091 μs | 0.0060 μs |  1.74 |    0.01 | 0.0114 |      - |    1120 B |        1.59 |
|                 |            |                |             |           |           |           |       |         |        |        |           |             |
| Encrypt_Medium  | ShortRun   | 3              | 1           |  2.499 μs | 0.4097 μs | 0.0225 μs |  1.12 |    0.01 | 0.0420 |      - |    3656 B |        5.19 |
| Encrypt_Large   | ShortRun   | 3              | 1           | 17.179 μs | 3.0200 μs | 0.1655 μs |  7.73 |    0.06 | 2.3499 | 0.5188 |  197193 B |      280.10 |
| Decrypt_Medium  | ShortRun   | 3              | 1           |  1.772 μs | 0.0617 μs | 0.0034 μs |  0.80 |    0.00 | 0.0267 |      - |    2384 B |        3.39 |
| Decrypt_Large   | ShortRun   | 3              | 1           | 12.725 μs | 4.0211 μs | 0.2204 μs |  5.73 |    0.09 | 1.5564 |      - |  131408 B |      186.66 |
| Decrypt_Short   | ShortRun   | 3              | 1           |  1.447 μs | 0.0279 μs | 0.0015 μs |  0.65 |    0.00 | 0.0038 |      - |     416 B |        0.59 |
| Encrypt_Short   | ShortRun   | 3              | 1           |  2.221 μs | 0.0302 μs | 0.0017 μs |  1.00 |    0.00 | 0.0076 |      - |     704 B |        1.00 |
| Roundtrip_Short | ShortRun   | 3              | 1           |  3.699 μs | 0.0928 μs | 0.0051 μs |  1.67 |    0.00 | 0.0114 |      - |    1120 B |        1.59 |
