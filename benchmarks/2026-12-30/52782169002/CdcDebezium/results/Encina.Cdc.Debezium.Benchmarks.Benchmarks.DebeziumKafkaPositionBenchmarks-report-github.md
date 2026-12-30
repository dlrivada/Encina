```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 4.13GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.39 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean         | Error         | StdDev     | Gen0   | Allocated |
|----------------- |-------------:|--------------:|-----------:|-------:|----------:|
| ComparePositions |     3.441 ns |     0.0841 ns |  0.0046 ns |      - |         - |
| FromBytes        | 1,457.945 ns | 1,154.6182 ns | 63.2885 ns | 0.0076 |     744 B |
| ToBytes          |   532.358 ns |    64.9504 ns |  3.5602 ns | 0.0029 |     264 B |
