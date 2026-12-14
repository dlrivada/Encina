```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.97GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.48 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-NUBXJZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method      | Job        | IterationCount | LaunchCount | WarmupCount | Mean            | Error          | StdDev        | Median          | Ratio    | RatioSD  | Gen0   | Allocated | Alloc Ratio |
|------------ |----------- |--------------- |------------ |------------ |----------------:|---------------:|--------------:|----------------:|---------:|---------:|-------:|----------:|------------:|
| Add         | Job-NUBXJZ | 20             | Default     | 5           |       620.62 ns |      68.218 ns |     72.992 ns |       613.22 ns |     1.00 |     0.00 | 0.0010 |     144 B |        1.00 |
| Exists_Hit  | Job-NUBXJZ | 20             | Default     | 5           |        48.91 ns |       0.155 ns |      0.179 ns |        48.98 ns |     0.08 |     0.01 |      - |         - |        0.00 |
| Exists_Miss | Job-NUBXJZ | 20             | Default     | 5           |        16.65 ns |       0.059 ns |      0.068 ns |        16.63 ns |     0.03 |     0.00 |      - |         - |        0.00 |
| Cleanup     | Job-NUBXJZ | 20             | Default     | 5           | 5,423,766.30 ns |  22,233.922 ns | 24,712.946 ns | 5,418,295.13 ns | 8,857.24 | 1,046.26 |      - |  209572 B |    1,455.36 |
|             |            |                |             |             |                 |                |               |                 |          |          |        |           |             |
| Add         | ShortRun   | 3              | 1           | 3           |       892.56 ns |  11,127.207 ns |    609.920 ns |       560.02 ns |     1.00 |     0.00 | 0.0010 |     144 B |        1.00 |
| Exists_Hit  | ShortRun   | 3              | 1           | 3           |        47.80 ns |       1.769 ns |      0.097 ns |        47.85 ns |     0.07 |     0.03 |      - |         - |        0.00 |
| Exists_Miss | ShortRun   | 3              | 1           | 3           |        16.93 ns |       0.361 ns |      0.020 ns |        16.93 ns |     0.02 |     0.01 |      - |         - |        0.00 |
| Cleanup     | ShortRun   | 3              | 1           | 3           | 5,355,410.83 ns | 525,271.237 ns | 28,791.889 ns | 5,343,944.97 ns | 7,731.03 | 3,297.08 |      - |  209572 B |    1,455.36 |
