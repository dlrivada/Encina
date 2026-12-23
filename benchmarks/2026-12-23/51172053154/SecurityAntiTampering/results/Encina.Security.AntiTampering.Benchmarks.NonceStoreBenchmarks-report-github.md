```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.79GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.59 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-NUBXJZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method      | Job        | IterationCount | LaunchCount | WarmupCount | Mean            | Error          | StdDev        | Median          | Ratio    | RatioSD  | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------ |----------- |--------------- |------------ |------------ |----------------:|---------------:|--------------:|----------------:|---------:|---------:|-------:|-------:|----------:|------------:|
| Add         | Job-NUBXJZ | 20             | Default     | 5           |       841.09 ns |      69.156 ns |     67.921 ns |       846.63 ns |     1.00 |     0.00 | 0.0057 | 0.0048 |     144 B |        1.00 |
| Exists_Hit  | Job-NUBXJZ | 20             | Default     | 5           |        54.35 ns |       0.069 ns |      0.074 ns |        54.35 ns |     0.07 |     0.01 |      - |      - |         - |        0.00 |
| Exists_Miss | Job-NUBXJZ | 20             | Default     | 5           |        22.91 ns |       0.036 ns |      0.038 ns |        22.90 ns |     0.03 |     0.00 |      - |      - |         - |        0.00 |
| Cleanup     | Job-NUBXJZ | 20             | Default     | 5           | 5,415,607.56 ns |  29,136.901 ns | 33,554.098 ns | 5,413,106.56 ns | 6,478.96 |   519.29 | 7.8125 |      - |  209572 B |    1,455.36 |
|             |            |                |             |             |                 |                |               |                 |          |          |        |        |           |             |
| Add         | ShortRun   | 3              | 1           | 3           |     1,041.09 ns |  11,467.617 ns |    628.579 ns |       713.24 ns |     1.00 |     0.00 | 0.0057 | 0.0048 |     144 B |        1.00 |
| Exists_Hit  | ShortRun   | 3              | 1           | 3           |        54.63 ns |       0.285 ns |      0.016 ns |        54.62 ns |     0.06 |     0.03 |      - |      - |         - |        0.00 |
| Exists_Miss | ShortRun   | 3              | 1           | 3           |        23.41 ns |       0.359 ns |      0.020 ns |        23.42 ns |     0.03 |     0.01 |      - |      - |         - |        0.00 |
| Cleanup     | ShortRun   | 3              | 1           | 3           | 5,409,084.90 ns | 556,231.203 ns | 30,488.909 ns | 5,419,706.79 ns | 6,347.77 | 2,488.63 | 7.8125 |      - |  209572 B |    1,455.36 |
