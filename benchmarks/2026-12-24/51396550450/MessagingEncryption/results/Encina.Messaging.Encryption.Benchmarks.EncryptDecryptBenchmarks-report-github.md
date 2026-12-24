```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.00GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.18 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method          | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|---------------- |----------- |--------------- |------------ |----------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| Encrypt_Medium  | Job-YFEFPZ | 10             | Default     |  3.841 μs | 0.0341 μs | 0.0226 μs |  1.17 |    0.01 | 0.0381 |      - |    3656 B |        5.19 |
| Encrypt_Large   | Job-YFEFPZ | 10             | Default     | 30.424 μs | 0.8387 μs | 0.4991 μs |  9.29 |    0.15 | 2.3193 | 0.4883 |  197193 B |      280.10 |
| Decrypt_Medium  | Job-YFEFPZ | 10             | Default     |  2.671 μs | 0.0078 μs | 0.0046 μs |  0.82 |    0.00 | 0.0267 |      - |    2384 B |        3.39 |
| Decrypt_Large   | Job-YFEFPZ | 10             | Default     | 21.441 μs | 0.3761 μs | 0.2488 μs |  6.55 |    0.07 | 1.5564 |      - |  131408 B |      186.66 |
| Decrypt_Short   | Job-YFEFPZ | 10             | Default     |  2.333 μs | 0.0047 μs | 0.0025 μs |  0.71 |    0.00 | 0.0038 |      - |     416 B |        0.59 |
| Encrypt_Short   | Job-YFEFPZ | 10             | Default     |  3.275 μs | 0.0084 μs | 0.0044 μs |  1.00 |    0.00 | 0.0076 |      - |     704 B |        1.00 |
| Roundtrip_Short | Job-YFEFPZ | 10             | Default     |  5.681 μs | 0.0203 μs | 0.0134 μs |  1.73 |    0.00 | 0.0076 |      - |    1120 B |        1.59 |
|                 |            |                |             |           |           |           |       |         |        |        |           |             |
| Encrypt_Medium  | ShortRun   | 3              | 1           |  3.865 μs | 0.9823 μs | 0.0538 μs |  1.19 |    0.02 | 0.0420 |      - |    3656 B |        5.19 |
| Encrypt_Large   | ShortRun   | 3              | 1           | 30.613 μs | 7.8969 μs | 0.4329 μs |  9.39 |    0.15 | 2.3193 | 0.4883 |  197193 B |      280.10 |
| Decrypt_Medium  | ShortRun   | 3              | 1           |  2.678 μs | 0.2004 μs | 0.0110 μs |  0.82 |    0.01 | 0.0267 |      - |    2384 B |        3.39 |
| Decrypt_Large   | ShortRun   | 3              | 1           | 21.663 μs | 4.2602 μs | 0.2335 μs |  6.65 |    0.09 | 1.5564 |      - |  131408 B |      186.66 |
| Decrypt_Short   | ShortRun   | 3              | 1           |  2.312 μs | 0.1903 μs | 0.0104 μs |  0.71 |    0.01 | 0.0038 |      - |     416 B |        0.59 |
| Encrypt_Short   | ShortRun   | 3              | 1           |  3.259 μs | 0.6890 μs | 0.0378 μs |  1.00 |    0.00 | 0.0076 |      - |     704 B |        1.00 |
| Roundtrip_Short | ShortRun   | 3              | 1           |  5.628 μs | 0.2160 μs | 0.0118 μs |  1.73 |    0.02 | 0.0076 |      - |    1120 B |        1.59 |
