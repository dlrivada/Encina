```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.47 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-NUBXJZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method      | Job        | IterationCount | LaunchCount | WarmupCount | Mean            | Error          | StdDev        | Median          | Ratio    | RatioSD  | Gen0   | Allocated | Alloc Ratio |
|------------ |----------- |--------------- |------------ |------------ |----------------:|---------------:|--------------:|----------------:|---------:|---------:|-------:|----------:|------------:|
| Add         | Job-NUBXJZ | 20             | Default     | 5           |       671.95 ns |      69.680 ns |     74.557 ns |       664.98 ns |     1.00 |     0.00 | 0.0010 |     144 B |        1.00 |
| Exists_Hit  | Job-NUBXJZ | 20             | Default     | 5           |        47.42 ns |       0.082 ns |      0.091 ns |        47.41 ns |     0.07 |     0.01 |      - |         - |        0.00 |
| Exists_Miss | Job-NUBXJZ | 20             | Default     | 5           |        16.98 ns |       0.042 ns |      0.048 ns |        16.97 ns |     0.03 |     0.00 |      - |         - |        0.00 |
| Cleanup     | Job-NUBXJZ | 20             | Default     | 5           | 5,424,104.95 ns |  41,635.821 ns | 47,947.873 ns | 5,438,903.30 ns | 8,165.98 |   880.76 |      - |  209580 B |    1,455.42 |
|             |            |                |             |             |                 |                |               |                 |          |          |        |           |             |
| Add         | ShortRun   | 3              | 1           | 3           |       898.35 ns |  12,415.057 ns |    680.511 ns |       525.87 ns |     1.00 |     0.00 | 0.0010 |     144 B |        1.00 |
| Exists_Hit  | ShortRun   | 3              | 1           | 3           |        47.26 ns |       0.885 ns |      0.048 ns |        47.27 ns |     0.07 |     0.03 |      - |         - |        0.00 |
| Exists_Miss | ShortRun   | 3              | 1           | 3           |        17.07 ns |       0.420 ns |      0.023 ns |        17.07 ns |     0.03 |     0.01 |      - |         - |        0.00 |
| Cleanup     | ShortRun   | 3              | 1           | 3           | 5,389,767.86 ns | 401,833.613 ns | 22,025.856 ns | 5,400,259.70 ns | 8,184.76 | 3,756.24 |      - |  209572 B |    1,455.36 |
