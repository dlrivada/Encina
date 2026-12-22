```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.06GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.62 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-NUBXJZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method      | Job        | IterationCount | LaunchCount | WarmupCount | Mean            | Error          | StdDev        | Median          | Ratio    | RatioSD  | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------ |----------- |--------------- |------------ |------------ |----------------:|---------------:|--------------:|----------------:|---------:|---------:|-------:|-------:|----------:|------------:|
| Add         | Job-NUBXJZ | 20             | Default     | 5           |       884.34 ns |      83.870 ns |     86.128 ns |       905.69 ns |     1.00 |     0.00 | 0.0086 | 0.0076 |     144 B |        1.00 |
| Exists_Hit  | Job-NUBXJZ | 20             | Default     | 5           |        39.74 ns |       0.366 ns |      0.392 ns |        39.59 ns |     0.05 |     0.00 |      - |      - |         - |        0.00 |
| Exists_Miss | Job-NUBXJZ | 20             | Default     | 5           |        15.22 ns |       0.114 ns |      0.122 ns |        15.20 ns |     0.02 |     0.00 |      - |      - |         - |        0.00 |
| Cleanup     | Job-NUBXJZ | 20             | Default     | 5           | 5,305,927.44 ns |  35,958.608 ns | 41,409.986 ns | 5,317,890.00 ns | 6,056.57 |   604.79 | 7.8125 |      - |  209572 B |    1,455.36 |
|             |            |                |             |             |                 |                |               |                 |          |          |        |        |           |             |
| Add         | ShortRun   | 3              | 1           | 3           |     1,017.90 ns |  11,660.527 ns |    639.153 ns |       690.75 ns |     1.00 |     0.00 | 0.0086 | 0.0076 |     144 B |        1.00 |
| Exists_Hit  | ShortRun   | 3              | 1           | 3           |        40.34 ns |      12.525 ns |      0.687 ns |        40.23 ns |     0.05 |     0.02 |      - |      - |         - |        0.00 |
| Exists_Miss | ShortRun   | 3              | 1           | 3           |        14.58 ns |       1.295 ns |      0.071 ns |        14.57 ns |     0.02 |     0.01 |      - |      - |         - |        0.00 |
| Cleanup     | ShortRun   | 3              | 1           | 3           | 5,310,413.17 ns | 279,877.055 ns | 15,341.006 ns | 5,307,582.84 ns | 6,480.37 | 2,628.89 | 7.8125 |      - |  209580 B |    1,455.42 |
