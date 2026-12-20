```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.39GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.42 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method               | Mean       | Error     | StdDev    | Median     | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------- |-----------:|----------:|----------:|-----------:|-------:|--------:|-------:|----------:|------------:|
| CompareFilePositions |   3.026 ns | 0.0593 ns | 0.0869 ns |   2.977 ns |   0.65 |    0.02 |      - |         - |        0.00 |
| CreateGtidPosition   |   4.686 ns | 0.0356 ns | 0.0499 ns |   4.675 ns |   1.00 |    0.00 | 0.0024 |      40 B |        1.00 |
| FromBytes            | 415.301 ns | 1.7328 ns | 2.5399 ns | 415.038 ns |  88.64 |    1.06 | 0.0410 |     688 B |       17.20 |
| ToBytes              | 579.744 ns | 5.2858 ns | 7.0563 ns | 582.924 ns | 123.73 |    1.95 | 0.0296 |     504 B |       12.60 |
