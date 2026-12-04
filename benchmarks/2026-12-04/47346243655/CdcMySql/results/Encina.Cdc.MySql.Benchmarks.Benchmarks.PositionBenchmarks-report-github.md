```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.77 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method               | Mean       | Error       | StdDev    | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------- |-----------:|------------:|----------:|-------:|--------:|-------:|----------:|------------:|
| CompareFilePositions |   3.882 ns |   0.7041 ns | 0.0386 ns |   0.62 |    0.01 |      - |         - |        0.00 |
| CreateGtidPosition   |   6.288 ns |   0.1406 ns | 0.0077 ns |   1.00 |    0.00 | 0.0024 |      40 B |        1.00 |
| FromBytes            | 527.576 ns |  78.2098 ns | 4.2869 ns |  83.90 |    0.60 | 0.0410 |     688 B |       17.20 |
| ToBytes              | 782.097 ns | 107.0767 ns | 5.8692 ns | 124.38 |    0.82 | 0.0296 |     504 B |       12.60 |
