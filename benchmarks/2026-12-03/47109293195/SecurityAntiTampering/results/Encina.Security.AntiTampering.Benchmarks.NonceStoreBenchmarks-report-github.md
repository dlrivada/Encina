```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.05 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-NUBXJZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4


```
| Method      | Job        | IterationCount | LaunchCount | WarmupCount | Mean            | Error          | StdDev        | Median          | Ratio    | RatioSD  | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------ |----------- |--------------- |------------ |------------ |----------------:|---------------:|--------------:|----------------:|---------:|---------:|-------:|-------:|----------:|------------:|
| Add         | Job-NUBXJZ | 20             | Default     | 5           |       893.55 ns |      98.588 ns |    101.243 ns |       919.71 ns |     1.00 |     0.00 | 0.0086 | 0.0076 |     144 B |        1.00 |
| Exists_Hit  | Job-NUBXJZ | 20             | Default     | 5           |        48.57 ns |       0.121 ns |      0.130 ns |        48.52 ns |     0.06 |     0.01 |      - |      - |         - |        0.00 |
| Exists_Miss | Job-NUBXJZ | 20             | Default     | 5           |        23.01 ns |       0.087 ns |      0.100 ns |        23.00 ns |     0.03 |     0.00 |      - |      - |         - |        0.00 |
| Cleanup     | Job-NUBXJZ | 20             | Default     | 5           | 5,274,271.70 ns |  20,972.928 ns | 21,537.653 ns | 5,275,355.73 ns | 5,981.45 |   726.21 | 7.8125 |      - |  209572 B |    1,455.36 |
|             |            |                |             |             |                 |                |               |                 |          |          |        |        |           |             |
| Add         | ShortRun   | 3              | 1           | 3           |     1,022.00 ns |  11,959.083 ns |    655.518 ns |       666.16 ns |     1.00 |     0.00 | 0.0086 | 0.0076 |     144 B |        1.00 |
| Exists_Hit  | ShortRun   | 3              | 1           | 3           |        47.76 ns |       3.295 ns |      0.181 ns |        47.67 ns |     0.06 |     0.02 |      - |      - |         - |        0.00 |
| Exists_Miss | ShortRun   | 3              | 1           | 3           |        19.84 ns |       4.926 ns |      0.270 ns |        19.81 ns |     0.02 |     0.01 |      - |      - |         - |        0.00 |
| Cleanup     | ShortRun   | 3              | 1           | 3           | 5,347,714.76 ns | 389,569.912 ns | 21,353.642 ns | 5,347,519.03 ns | 6,547.00 | 2,667.00 | 7.8125 |      - |  209572 B |    1,455.36 |
