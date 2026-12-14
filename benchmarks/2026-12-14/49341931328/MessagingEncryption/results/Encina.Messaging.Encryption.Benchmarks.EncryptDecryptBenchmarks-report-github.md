```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.25GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.5 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method          | Job        | IterationCount | LaunchCount | Mean      | Error      | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|---------------- |----------- |--------------- |------------ |----------:|-----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| Encrypt_Medium  | Job-YFEFPZ | 10             | Default     |  2.681 μs |  0.0190 μs | 0.0126 μs |  1.24 |    0.01 | 0.0420 |      - |    3656 B |        5.19 |
| Encrypt_Large   | Job-YFEFPZ | 10             | Default     | 19.663 μs |  3.7232 μs | 2.4626 μs |  9.11 |    1.09 | 2.3499 | 0.5188 |  197193 B |      280.10 |
| Decrypt_Medium  | Job-YFEFPZ | 10             | Default     |  1.771 μs |  0.0085 μs | 0.0056 μs |  0.82 |    0.00 | 0.0267 |      - |    2384 B |        3.39 |
| Decrypt_Large   | Job-YFEFPZ | 10             | Default     | 14.746 μs |  1.1596 μs | 0.7670 μs |  6.84 |    0.34 | 1.5564 |      - |  131408 B |      186.66 |
| Decrypt_Short   | Job-YFEFPZ | 10             | Default     |  1.451 μs |  0.0075 μs | 0.0050 μs |  0.67 |    0.00 | 0.0038 |      - |     416 B |        0.59 |
| Encrypt_Short   | Job-YFEFPZ | 10             | Default     |  2.157 μs |  0.0138 μs | 0.0091 μs |  1.00 |    0.00 | 0.0076 |      - |     704 B |        1.00 |
| Roundtrip_Short | Job-YFEFPZ | 10             | Default     |  3.702 μs |  0.0168 μs | 0.0111 μs |  1.72 |    0.01 | 0.0114 |      - |    1120 B |        1.59 |
|                 |            |                |             |           |            |           |       |         |        |        |           |             |
| Encrypt_Medium  | ShortRun   | 3              | 1           |  2.696 μs |  0.2952 μs | 0.0162 μs |  1.23 |    0.01 | 0.0420 |      - |    3656 B |        5.19 |
| Encrypt_Large   | ShortRun   | 3              | 1           | 17.928 μs |  4.2803 μs | 0.2346 μs |  8.16 |    0.09 | 2.3499 | 0.5188 |  197193 B |      280.10 |
| Decrypt_Medium  | ShortRun   | 3              | 1           |  1.766 μs |  0.0412 μs | 0.0023 μs |  0.80 |    0.00 | 0.0267 |      - |    2384 B |        3.39 |
| Decrypt_Large   | ShortRun   | 3              | 1           | 16.608 μs | 17.1118 μs | 0.9380 μs |  7.56 |    0.37 | 1.5564 |      - |  131408 B |      186.66 |
| Decrypt_Short   | ShortRun   | 3              | 1           |  1.448 μs |  0.0346 μs | 0.0019 μs |  0.66 |    0.00 | 0.0038 |      - |     416 B |        0.59 |
| Encrypt_Short   | ShortRun   | 3              | 1           |  2.197 μs |  0.0655 μs | 0.0036 μs |  1.00 |    0.00 | 0.0076 |      - |     704 B |        1.00 |
| Roundtrip_Short | ShortRun   | 3              | 1           |  3.741 μs |  0.0653 μs | 0.0036 μs |  1.70 |    0.00 | 0.0114 |      - |    1120 B |        1.59 |
