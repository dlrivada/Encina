```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  Job-NUBXJZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3


```
| Method      | Job        | IterationCount | LaunchCount | WarmupCount | Mean            | Error         | StdDev       | Median          | Ratio    | RatioSD  | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------ |----------- |--------------- |------------ |------------ |----------------:|--------------:|-------------:|----------------:|---------:|---------:|-------:|-------:|----------:|------------:|
| Add         | Job-NUBXJZ | 20             | Default     | 5           |       935.81 ns |    100.731 ns |   103.443 ns |       953.12 ns |     1.00 |     0.00 | 0.0086 | 0.0076 |     144 B |        1.00 |
| Exists_Hit  | Job-NUBXJZ | 20             | Default     | 5           |        57.52 ns |      0.134 ns |     0.155 ns |        57.51 ns |     0.06 |     0.01 |      - |      - |         - |        0.00 |
| Exists_Miss | Job-NUBXJZ | 20             | Default     | 5           |        24.56 ns |      0.144 ns |     0.160 ns |        24.59 ns |     0.03 |     0.00 |      - |      - |         - |        0.00 |
| Cleanup     | Job-NUBXJZ | 20             | Default     | 5           | 5,382,081.20 ns |  7,560.444 ns | 8,089.591 ns | 5,381,193.89 ns | 5,820.35 |   650.96 | 7.8125 |      - |  209572 B |    1,455.36 |
|             |            |                |             |             |                 |               |              |                 |          |          |        |        |           |             |
| Add         | ShortRun   | 3              | 1           | 3           |     1,136.25 ns | 13,805.491 ns |   756.726 ns |       731.60 ns |     1.00 |     0.00 | 0.0086 | 0.0076 |     144 B |        1.00 |
| Exists_Hit  | ShortRun   | 3              | 1           | 3           |        56.99 ns |      1.420 ns |     0.078 ns |        57.02 ns |     0.06 |     0.03 |      - |      - |         - |        0.00 |
| Exists_Miss | ShortRun   | 3              | 1           | 3           |        24.58 ns |      4.260 ns |     0.234 ns |        24.53 ns |     0.03 |     0.01 |      - |      - |         - |        0.00 |
| Cleanup     | ShortRun   | 3              | 1           | 3           | 5,386,606.90 ns | 33,132.979 ns | 1,816.130 ns | 5,386,101.31 ns | 6,036.27 | 2,534.85 | 7.8125 |      - |  209597 B |    1,455.53 |
