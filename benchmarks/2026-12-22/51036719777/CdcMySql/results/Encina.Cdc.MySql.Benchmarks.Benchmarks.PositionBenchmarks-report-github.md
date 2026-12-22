```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.51GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method               | Mean       | Error      | StdDev    | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------- |-----------:|-----------:|----------:|-------:|--------:|-------:|----------:|------------:|
| CompareFilePositions |   2.948 ns |  0.0922 ns | 0.0051 ns |   0.64 |    0.00 |      - |         - |        0.00 |
| CreateGtidPosition   |   4.596 ns |  0.1407 ns | 0.0077 ns |   1.00 |    0.00 | 0.0024 |      40 B |        1.00 |
| FromBytes            | 402.440 ns | 43.5354 ns | 2.3863 ns |  87.57 |    0.47 | 0.0410 |     688 B |       17.20 |
| ToBytes              | 581.130 ns | 13.7780 ns | 0.7552 ns | 126.45 |    0.23 | 0.0296 |     504 B |       12.60 |
