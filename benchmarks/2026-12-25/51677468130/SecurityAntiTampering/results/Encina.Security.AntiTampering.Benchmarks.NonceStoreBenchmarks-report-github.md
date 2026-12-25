```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.43 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-NUBXJZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method      | Job        | IterationCount | LaunchCount | WarmupCount | Mean            | Error         | StdDev        | Median          | Ratio    | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------ |----------- |--------------- |------------ |------------ |----------------:|--------------:|--------------:|----------------:|---------:|--------:|-------:|----------:|------------:|
| Add         | Job-NUBXJZ | 20             | Default     | 5           |       578.79 ns |     57.283 ns |     61.292 ns |       592.94 ns |     1.00 |    0.00 | 0.0010 |     144 B |        1.00 |
| Exists_Hit  | Job-NUBXJZ | 20             | Default     | 5           |        47.55 ns |      0.078 ns |      0.084 ns |        47.52 ns |     0.08 |    0.01 |      - |         - |        0.00 |
| Exists_Miss | Job-NUBXJZ | 20             | Default     | 5           |        19.72 ns |      0.107 ns |      0.123 ns |        19.69 ns |     0.03 |    0.00 |      - |         - |        0.00 |
| Cleanup     | Job-NUBXJZ | 20             | Default     | 5           | 5,285,072.76 ns | 25,692.599 ns | 29,587.635 ns | 5,283,635.45 ns | 9,230.47 |  970.15 |      - |  209572 B |    1,455.36 |
|             |            |                |             |             |                 |               |               |                 |          |         |        |           |             |
| Add         | MediumRun  | 15             | 2           | 10          |       597.95 ns |     43.171 ns |     61.915 ns |       592.22 ns |     1.00 |    0.00 | 0.0010 |     144 B |        1.00 |
| Exists_Hit  | MediumRun  | 15             | 2           | 10          |        46.26 ns |      0.087 ns |      0.131 ns |        46.27 ns |     0.08 |    0.01 |      - |         - |        0.00 |
| Exists_Miss | MediumRun  | 15             | 2           | 10          |        20.44 ns |      0.387 ns |      0.567 ns |        20.05 ns |     0.03 |    0.00 |      - |         - |        0.00 |
| Cleanup     | MediumRun  | 15             | 2           | 10          | 5,269,527.65 ns | 16,340.780 ns | 23,952.105 ns | 5,266,645.91 ns | 8,900.26 |  869.04 |      - |  209572 B |    1,455.36 |
