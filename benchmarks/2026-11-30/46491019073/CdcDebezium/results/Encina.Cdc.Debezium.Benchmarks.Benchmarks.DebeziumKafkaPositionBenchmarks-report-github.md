```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.04GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.28 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean         | Error      | StdDev    | Gen0   | Allocated |
|----------------- |-------------:|-----------:|----------:|-------:|----------:|
| ComparePositions |     3.689 ns |  0.0709 ns | 0.0039 ns |      - |         - |
| FromBytes        | 1,452.860 ns | 42.9789 ns | 2.3558 ns | 0.0076 |     744 B |
| ToBytes          |   581.030 ns | 16.4494 ns | 0.9016 ns | 0.0029 |     264 B |
