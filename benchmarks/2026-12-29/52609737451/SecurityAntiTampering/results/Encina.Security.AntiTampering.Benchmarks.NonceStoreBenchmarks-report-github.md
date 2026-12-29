```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.18 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-NUBXJZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method      | Job        | IterationCount | LaunchCount | WarmupCount | Mean            | Error          | StdDev        | Median          | Ratio    | RatioSD  | Gen0   | Allocated | Alloc Ratio |
|------------ |----------- |--------------- |------------ |------------ |----------------:|---------------:|--------------:|----------------:|---------:|---------:|-------:|----------:|------------:|
| Add         | Job-NUBXJZ | 20             | Default     | 5           |       571.15 ns |      56.596 ns |     60.557 ns |       586.89 ns |     1.00 |     0.00 | 0.0010 |     144 B |        1.00 |
| Exists_Hit  | Job-NUBXJZ | 20             | Default     | 5           |        47.65 ns |       0.237 ns |      0.243 ns |        47.56 ns |     0.08 |     0.01 |      - |         - |        0.00 |
| Exists_Miss | Job-NUBXJZ | 20             | Default     | 5           |        21.24 ns |       0.100 ns |      0.115 ns |        21.26 ns |     0.04 |     0.00 |      - |         - |        0.00 |
| Cleanup     | Job-NUBXJZ | 20             | Default     | 5           | 5,344,480.00 ns |  15,662.381 ns | 17,408.695 ns | 5,347,244.48 ns | 9,466.19 | 1,066.89 |      - |  209572 B |    1,455.36 |
|             |            |                |             |             |                 |                |               |                 |          |          |        |           |             |
| Add         | ShortRun   | 3              | 1           | 3           |       826.72 ns |  11,428.653 ns |    626.443 ns |       520.96 ns |     1.00 |     0.00 | 0.0010 |     144 B |        1.00 |
| Exists_Hit  | ShortRun   | 3              | 1           | 3           |        47.80 ns |       0.623 ns |      0.034 ns |        47.79 ns |     0.08 |     0.04 |      - |         - |        0.00 |
| Exists_Miss | ShortRun   | 3              | 1           | 3           |        20.10 ns |       1.437 ns |      0.079 ns |        20.07 ns |     0.03 |     0.02 |      - |         - |        0.00 |
| Cleanup     | ShortRun   | 3              | 1           | 3           | 5,286,045.67 ns | 451,855.533 ns | 24,767.727 ns | 5,289,815.91 ns | 8,799.12 | 4,201.73 |      - |  209572 B |    1,455.36 |
