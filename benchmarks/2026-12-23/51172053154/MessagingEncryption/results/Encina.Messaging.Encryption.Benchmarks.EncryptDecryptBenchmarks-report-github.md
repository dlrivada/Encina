```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 4.17GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.15 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method          | Job        | IterationCount | LaunchCount | Mean      | Error      | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|---------------- |----------- |--------------- |------------ |----------:|-----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| Encrypt_Medium  | Job-YFEFPZ | 10             | Default     |  2.315 μs |  0.0133 μs | 0.0070 μs |  1.17 |    0.00 | 0.0420 |      - |    3656 B |        5.19 |
| Encrypt_Large   | Job-YFEFPZ | 10             | Default     | 16.275 μs |  0.0819 μs | 0.0428 μs |  8.23 |    0.03 | 2.3499 | 0.5188 |  197193 B |      280.10 |
| Decrypt_Medium  | Job-YFEFPZ | 10             | Default     |  1.546 μs |  0.0055 μs | 0.0033 μs |  0.78 |    0.00 | 0.0267 |      - |    2384 B |        3.39 |
| Decrypt_Large   | Job-YFEFPZ | 10             | Default     | 12.040 μs |  1.1442 μs | 0.7568 μs |  6.09 |    0.37 | 1.5564 |      - |  131408 B |      186.66 |
| Decrypt_Short   | Job-YFEFPZ | 10             | Default     |  1.431 μs |  0.1570 μs | 0.1038 μs |  0.72 |    0.05 | 0.0038 |      - |     416 B |        0.59 |
| Encrypt_Short   | Job-YFEFPZ | 10             | Default     |  1.978 μs |  0.0084 μs | 0.0056 μs |  1.00 |    0.00 | 0.0076 |      - |     704 B |        1.00 |
| Roundtrip_Short | Job-YFEFPZ | 10             | Default     |  3.431 μs |  0.0145 μs | 0.0076 μs |  1.73 |    0.01 | 0.0114 |      - |    1120 B |        1.59 |
|                 |            |                |             |           |            |           |       |         |        |        |           |             |
| Encrypt_Medium  | ShortRun   | 3              | 1           |  2.336 μs |  0.1960 μs | 0.0107 μs |  1.18 |    0.01 | 0.0420 |      - |    3656 B |        5.19 |
| Encrypt_Large   | ShortRun   | 3              | 1           | 16.269 μs |  0.6333 μs | 0.0347 μs |  8.19 |    0.02 | 2.3499 | 0.5188 |  197193 B |      280.10 |
| Decrypt_Medium  | ShortRun   | 3              | 1           |  1.701 μs |  2.4127 μs | 0.1323 μs |  0.86 |    0.06 | 0.0267 |      - |    2384 B |        3.39 |
| Decrypt_Large   | ShortRun   | 3              | 1           | 11.982 μs | 11.8807 μs | 0.6512 μs |  6.03 |    0.28 | 1.5564 |      - |  131408 B |      186.66 |
| Decrypt_Short   | ShortRun   | 3              | 1           |  1.396 μs |  0.0834 μs | 0.0046 μs |  0.70 |    0.00 | 0.0038 |      - |     416 B |        0.59 |
| Encrypt_Short   | ShortRun   | 3              | 1           |  1.986 μs |  0.0869 μs | 0.0048 μs |  1.00 |    0.00 | 0.0076 |      - |     704 B |        1.00 |
| Roundtrip_Short | ShortRun   | 3              | 1           |  3.409 μs |  0.1639 μs | 0.0090 μs |  1.72 |    0.01 | 0.0114 |      - |    1120 B |        1.59 |
