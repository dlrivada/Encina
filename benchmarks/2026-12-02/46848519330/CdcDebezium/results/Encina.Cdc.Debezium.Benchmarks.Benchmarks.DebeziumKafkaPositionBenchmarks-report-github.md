```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.15GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.39 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean         | Error       | StdDev    | Gen0   | Allocated |
|----------------- |-------------:|------------:|----------:|-------:|----------:|
| ComparePositions |     3.985 ns |   0.0896 ns | 0.0049 ns |      - |         - |
| FromBytes        | 1,508.934 ns | 116.1539 ns | 6.3668 ns | 0.0076 |     744 B |
| ToBytes          |   564.886 ns |  14.4938 ns | 0.7945 ns | 0.0029 |     264 B |
