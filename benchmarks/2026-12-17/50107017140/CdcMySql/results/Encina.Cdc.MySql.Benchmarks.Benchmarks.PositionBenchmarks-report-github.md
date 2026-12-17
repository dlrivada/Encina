```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.04GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.01 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method               | Mean       | Error       | StdDev    | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------- |-----------:|------------:|----------:|-------:|--------:|-------:|----------:|------------:|
| CompareFilePositions |   3.081 ns |   0.8116 ns | 0.0445 ns |   0.62 |    0.01 |      - |         - |        0.00 |
| CreateGtidPosition   |   4.988 ns |   0.6668 ns | 0.0365 ns |   1.00 |    0.00 | 0.0024 |      40 B |        1.00 |
| FromBytes            | 436.967 ns | 150.9909 ns | 8.2763 ns |  87.60 |    1.54 | 0.0410 |     688 B |       17.20 |
| ToBytes              | 610.531 ns | 157.0154 ns | 8.6065 ns | 122.40 |    1.68 | 0.0296 |     504 B |       12.60 |
