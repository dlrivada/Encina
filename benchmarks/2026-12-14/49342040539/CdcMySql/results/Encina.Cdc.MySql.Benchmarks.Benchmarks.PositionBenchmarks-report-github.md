```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.64 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method               | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------- |-----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| CompareFilePositions |   6.090 ns |  0.7423 ns | 0.0407 ns |  0.61 |    0.00 |      - |         - |        0.00 |
| CreateGtidPosition   |  10.013 ns |  0.1390 ns | 0.0076 ns |  1.00 |    0.00 | 0.0005 |      40 B |        1.00 |
| FromBytes            | 792.768 ns | 28.8946 ns | 1.5838 ns | 79.17 |    0.15 | 0.0076 |     688 B |       17.20 |
| ToBytes              | 892.597 ns | 28.1707 ns | 1.5441 ns | 89.14 |    0.15 | 0.0057 |     504 B |       12.60 |
