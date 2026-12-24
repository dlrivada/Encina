```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.27GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.6 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-NUBXJZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method      | Job        | IterationCount | LaunchCount | WarmupCount | Mean            | Error          | StdDev       | Median          | Ratio    | RatioSD  | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------ |----------- |--------------- |------------ |------------ |----------------:|---------------:|-------------:|----------------:|---------:|---------:|-------:|-------:|----------:|------------:|
| Add         | Job-NUBXJZ | 20             | Default     | 5           |       828.43 ns |      86.955 ns |    89.297 ns |       857.74 ns |     1.00 |     0.00 | 0.0086 | 0.0076 |     144 B |        1.00 |
| Exists_Hit  | Job-NUBXJZ | 20             | Default     | 5           |        42.01 ns |       0.572 ns |     0.636 ns |        41.94 ns |     0.05 |     0.01 |      - |      - |         - |        0.00 |
| Exists_Miss | Job-NUBXJZ | 20             | Default     | 5           |        13.96 ns |       0.174 ns |     0.200 ns |        13.96 ns |     0.02 |     0.00 |      - |      - |         - |        0.00 |
| Cleanup     | Job-NUBXJZ | 20             | Default     | 5           | 5,214,681.27 ns |   8,898.338 ns | 9,521.122 ns | 5,215,003.58 ns | 6,372.54 |   751.48 | 7.8125 |      - |  209572 B |    1,455.36 |
|             |            |                |             |             |                 |                |              |                 |          |          |        |        |           |             |
| Add         | ShortRun   | 3              | 1           | 3           |       955.11 ns |  10,266.093 ns |   562.719 ns |       661.41 ns |     1.00 |     0.00 | 0.0086 | 0.0076 |     144 B |        1.00 |
| Exists_Hit  | ShortRun   | 3              | 1           | 3           |        41.67 ns |       0.597 ns |     0.033 ns |        41.66 ns |     0.05 |     0.02 |      - |      - |         - |        0.00 |
| Exists_Miss | ShortRun   | 3              | 1           | 3           |        14.14 ns |       7.020 ns |     0.385 ns |        13.92 ns |     0.02 |     0.01 |      - |      - |         - |        0.00 |
| Cleanup     | ShortRun   | 3              | 1           | 3           | 5,262,197.97 ns | 161,211.850 ns | 8,836.565 ns | 5,257,627.24 ns | 6,669.08 | 2,565.53 | 7.8125 |      - |  209572 B |    1,455.36 |
