```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.34GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.15 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                     | Mean      | Error      | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------:|-----------:|----------:|------:|-------:|----------:|------------:|
| CreateChangeEvent          | 25.735 ns |  2.4935 ns | 0.1367 ns |  0.72 | 0.0016 |     136 B |        2.43 |
| ChangeEvent_Equals         |  3.580 ns |  0.7889 ns | 0.0432 ns |  0.10 |      - |         - |        0.00 |
| ChangeEvent_WithExpression | 14.997 ns |  1.5776 ns | 0.0865 ns |  0.42 | 0.0007 |      56 B |        1.00 |
| CreateChangeMetadata       | 35.888 ns | 14.7591 ns | 0.8090 ns |  1.00 | 0.0007 |      56 B |        1.00 |
