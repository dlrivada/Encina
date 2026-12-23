```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.66GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.24 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method          | Job        | IterationCount | LaunchCount | Mean      | Error      | StdDev    | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|---------------- |----------- |--------------- |------------ |----------:|-----------:|----------:|------:|--------:|--------:|-------:|----------:|------------:|
| Encrypt_Medium  | Job-YFEFPZ | 10             | Default     |  3.534 μs |  0.0509 μs | 0.0337 μs |  1.17 |    0.01 |  0.2174 |      - |    3656 B |        5.19 |
| Encrypt_Large   | Job-YFEFPZ | 10             | Default     | 17.926 μs |  0.2241 μs | 0.1334 μs |  5.96 |    0.06 | 11.7493 |      - |  197195 B |      280.11 |
| Decrypt_Medium  | Job-YFEFPZ | 10             | Default     |  2.540 μs |  0.0180 μs | 0.0107 μs |  0.84 |    0.01 |  0.1411 |      - |    2384 B |        3.39 |
| Decrypt_Large   | Job-YFEFPZ | 10             | Default     | 13.360 μs |  0.3250 μs | 0.2150 μs |  4.44 |    0.08 |  7.8430 | 0.9766 |  131410 B |      186.66 |
| Decrypt_Short   | Job-YFEFPZ | 10             | Default     |  1.932 μs |  0.0161 μs | 0.0107 μs |  0.64 |    0.01 |  0.0229 |      - |     416 B |        0.59 |
| Encrypt_Short   | Job-YFEFPZ | 10             | Default     |  3.009 μs |  0.0379 μs | 0.0251 μs |  1.00 |    0.00 |  0.0420 |      - |     704 B |        1.00 |
| Roundtrip_Short | Job-YFEFPZ | 10             | Default     |  5.033 μs |  0.0538 μs | 0.0356 μs |  1.67 |    0.02 |  0.0610 |      - |    1120 B |        1.59 |
|                 |            |                |             |           |            |           |       |         |         |        |           |             |
| Encrypt_Medium  | ShortRun   | 3              | 1           |  3.550 μs |  0.8957 μs | 0.0491 μs |  1.11 |    0.01 |  0.2174 |      - |    3656 B |        5.19 |
| Encrypt_Large   | ShortRun   | 3              | 1           | 17.644 μs | 15.2269 μs | 0.8346 μs |  5.49 |    0.23 | 11.7493 |      - |  197195 B |      280.11 |
| Decrypt_Medium  | ShortRun   | 3              | 1           |  2.360 μs |  0.8308 μs | 0.0455 μs |  0.73 |    0.01 |  0.1411 |      - |    2384 B |        3.39 |
| Decrypt_Large   | ShortRun   | 3              | 1           | 13.841 μs |  4.5015 μs | 0.2467 μs |  4.31 |    0.07 |  7.8430 | 0.9766 |  131410 B |      186.66 |
| Decrypt_Short   | ShortRun   | 3              | 1           |  1.930 μs |  0.0603 μs | 0.0033 μs |  0.60 |    0.00 |  0.0229 |      - |     416 B |        0.59 |
| Encrypt_Short   | ShortRun   | 3              | 1           |  3.211 μs |  0.1795 μs | 0.0098 μs |  1.00 |    0.00 |  0.0420 |      - |     704 B |        1.00 |
| Roundtrip_Short | ShortRun   | 3              | 1           |  5.100 μs |  0.8804 μs | 0.0483 μs |  1.59 |    0.01 |  0.0610 |      - |    1120 B |        1.59 |
