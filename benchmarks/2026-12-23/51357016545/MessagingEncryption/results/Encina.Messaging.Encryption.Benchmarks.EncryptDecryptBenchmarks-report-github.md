```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.93 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method          | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|---------------- |----------- |--------------- |------------ |----------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| Encrypt_Medium  | Job-YFEFPZ | 10             | Default     |  2.655 μs | 0.0308 μs | 0.0183 μs |  1.20 |    0.01 | 0.0420 |      - |    3656 B |        5.19 |
| Encrypt_Large   | Job-YFEFPZ | 10             | Default     | 17.087 μs | 0.4543 μs | 0.3005 μs |  7.72 |    0.13 | 2.3499 | 0.5188 |  197193 B |      280.10 |
| Decrypt_Medium  | Job-YFEFPZ | 10             | Default     |  1.703 μs | 0.0631 μs | 0.0417 μs |  0.77 |    0.02 | 0.0267 |      - |    2384 B |        3.39 |
| Decrypt_Large   | Job-YFEFPZ | 10             | Default     | 11.852 μs | 0.2292 μs | 0.1516 μs |  5.35 |    0.07 | 1.5564 |      - |  131408 B |      186.66 |
| Decrypt_Short   | Job-YFEFPZ | 10             | Default     |  1.455 μs | 0.0069 μs | 0.0041 μs |  0.66 |    0.00 | 0.0038 |      - |     416 B |        0.59 |
| Encrypt_Short   | Job-YFEFPZ | 10             | Default     |  2.215 μs | 0.0071 μs | 0.0047 μs |  1.00 |    0.00 | 0.0076 |      - |     704 B |        1.00 |
| Roundtrip_Short | Job-YFEFPZ | 10             | Default     |  3.678 μs | 0.0167 μs | 0.0110 μs |  1.66 |    0.01 | 0.0114 |      - |    1120 B |        1.59 |
|                 |            |                |             |           |           |           |       |         |        |        |           |             |
| Encrypt_Medium  | ShortRun   | 3              | 1           |  2.618 μs | 0.1717 μs | 0.0094 μs |  1.21 |    0.01 | 0.0420 |      - |    3656 B |        5.19 |
| Encrypt_Large   | ShortRun   | 3              | 1           | 17.294 μs | 3.4343 μs | 0.1882 μs |  8.00 |    0.09 | 2.3499 | 0.5188 |  197193 B |      280.10 |
| Decrypt_Medium  | ShortRun   | 3              | 1           |  1.795 μs | 0.0655 μs | 0.0036 μs |  0.83 |    0.01 | 0.0267 |      - |    2384 B |        3.39 |
| Decrypt_Large   | ShortRun   | 3              | 1           | 12.039 μs | 1.8963 μs | 0.1039 μs |  5.57 |    0.05 | 1.5564 |      - |  131408 B |      186.66 |
| Decrypt_Short   | ShortRun   | 3              | 1           |  1.494 μs | 0.1006 μs | 0.0055 μs |  0.69 |    0.00 | 0.0038 |      - |     416 B |        0.59 |
| Encrypt_Short   | ShortRun   | 3              | 1           |  2.162 μs | 0.2652 μs | 0.0145 μs |  1.00 |    0.00 | 0.0076 |      - |     704 B |        1.00 |
| Roundtrip_Short | ShortRun   | 3              | 1           |  3.698 μs | 0.0456 μs | 0.0025 μs |  1.71 |    0.01 | 0.0114 |      - |    1120 B |        1.59 |
