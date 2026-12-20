```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.79GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.89 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  Job-NUBXJZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3


```
| Method      | Job        | IterationCount | LaunchCount | WarmupCount | Mean            | Error         | StdDev        | Ratio    | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------ |----------- |--------------- |------------ |------------ |----------------:|--------------:|--------------:|---------:|--------:|-------:|-------:|----------:|------------:|
| Add         | Job-NUBXJZ | 20             | Default     | 5           |       963.13 ns |     94.660 ns |     92.969 ns |     1.00 |    0.00 | 0.0086 | 0.0076 |     144 B |        1.00 |
| Exists_Hit  | Job-NUBXJZ | 20             | Default     | 5           |        57.21 ns |      0.230 ns |      0.256 ns |     0.06 |    0.01 |      - |      - |         - |        0.00 |
| Exists_Miss | Job-NUBXJZ | 20             | Default     | 5           |        24.35 ns |      0.072 ns |      0.080 ns |     0.03 |    0.00 |      - |      - |         - |        0.00 |
| Cleanup     | Job-NUBXJZ | 20             | Default     | 5           | 5,392,136.06 ns | 12,686.687 ns | 14,610.008 ns | 5,650.02 |  554.83 | 7.8125 |      - |  209572 B |    1,455.36 |
|             |            |                |             |             |                 |               |               |          |         |        |        |           |             |
| Add         | MediumRun  | 15             | 2           | 10          |       973.79 ns |     63.732 ns |     85.081 ns |     1.00 |    0.00 | 0.0086 | 0.0076 |     144 B |        1.00 |
| Exists_Hit  | MediumRun  | 15             | 2           | 10          |        58.72 ns |      0.856 ns |      1.200 ns |     0.06 |    0.01 |      - |      - |         - |        0.00 |
| Exists_Miss | MediumRun  | 15             | 2           | 10          |        24.27 ns |      0.059 ns |      0.083 ns |     0.03 |    0.00 |      - |      - |         - |        0.00 |
| Cleanup     | MediumRun  | 15             | 2           | 10          | 5,393,745.29 ns | 16,337.128 ns | 23,946.752 ns | 5,582.19 |  509.97 | 7.8125 |      - |  209572 B |    1,455.36 |
