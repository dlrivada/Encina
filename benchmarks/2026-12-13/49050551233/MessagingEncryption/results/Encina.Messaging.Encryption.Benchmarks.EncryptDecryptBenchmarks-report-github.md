```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.01GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.46 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method          | Job        | IterationCount | LaunchCount | WarmupCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|---------------- |----------- |--------------- |------------ |------------ |----------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| Encrypt_Medium  | Job-YFEFPZ | 10             | Default     | 3           |  2.677 μs | 0.0153 μs | 0.0101 μs |  1.24 |    0.00 | 0.0420 |      - |    3656 B |        5.19 |
| Encrypt_Large   | Job-YFEFPZ | 10             | Default     | 3           | 17.912 μs | 0.5901 μs | 0.3512 μs |  8.28 |    0.15 | 2.3499 | 0.5188 |  197193 B |      280.10 |
| Decrypt_Medium  | Job-YFEFPZ | 10             | Default     | 3           |  1.823 μs | 0.0053 μs | 0.0035 μs |  0.84 |    0.00 | 0.0267 |      - |    2384 B |        3.39 |
| Decrypt_Large   | Job-YFEFPZ | 10             | Default     | 3           | 13.119 μs | 0.5747 μs | 0.3802 μs |  6.06 |    0.17 | 1.5564 |      - |  131408 B |      186.66 |
| Decrypt_Short   | Job-YFEFPZ | 10             | Default     | 3           |  1.459 μs | 0.0071 μs | 0.0047 μs |  0.67 |    0.00 | 0.0038 |      - |     416 B |        0.59 |
| Encrypt_Short   | Job-YFEFPZ | 10             | Default     | 3           |  2.164 μs | 0.0048 μs | 0.0029 μs |  1.00 |    0.00 | 0.0076 |      - |     704 B |        1.00 |
| Roundtrip_Short | Job-YFEFPZ | 10             | Default     | 3           |  3.697 μs | 0.0061 μs | 0.0041 μs |  1.71 |    0.00 | 0.0114 |      - |    1120 B |        1.59 |
|                 |            |                |             |             |           |           |           |       |         |        |        |           |             |
| Encrypt_Medium  | MediumRun  | 15             | 2           | 10          |  2.615 μs | 0.0233 μs | 0.0349 μs |  1.19 |    0.02 | 0.0420 |      - |    3656 B |        5.19 |
| Encrypt_Large   | MediumRun  | 15             | 2           | 10          | 17.784 μs | 0.1363 μs | 0.1998 μs |  8.11 |    0.09 | 2.3499 | 0.5188 |  197193 B |      280.10 |
| Decrypt_Medium  | MediumRun  | 15             | 2           | 10          |  1.741 μs | 0.0097 μs | 0.0145 μs |  0.79 |    0.01 | 0.0267 |      - |    2384 B |        3.39 |
| Decrypt_Large   | MediumRun  | 15             | 2           | 10          | 12.806 μs | 0.1644 μs | 0.2305 μs |  5.84 |    0.11 | 1.5564 |      - |  131408 B |      186.66 |
| Decrypt_Short   | MediumRun  | 15             | 2           | 10          |  1.446 μs | 0.0038 μs | 0.0056 μs |  0.66 |    0.00 | 0.0038 |      - |     416 B |        0.59 |
| Encrypt_Short   | MediumRun  | 15             | 2           | 10          |  2.192 μs | 0.0056 μs | 0.0083 μs |  1.00 |    0.00 | 0.0076 |      - |     704 B |        1.00 |
| Roundtrip_Short | MediumRun  | 15             | 2           | 10          |  3.750 μs | 0.0143 μs | 0.0204 μs |  1.71 |    0.01 | 0.0114 |      - |    1120 B |        1.59 |
