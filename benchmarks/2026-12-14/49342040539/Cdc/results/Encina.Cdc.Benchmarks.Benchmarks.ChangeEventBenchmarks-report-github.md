```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.48 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                     | Mean      | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------:|----------:|----------:|------:|-------:|----------:|------------:|
| CreateChangeEvent          | 21.000 ns | 3.1647 ns | 0.1735 ns |  0.59 | 0.0016 |     136 B |        2.43 |
| ChangeEvent_Equals         |  2.915 ns | 0.1163 ns | 0.0064 ns |  0.08 |      - |         - |        0.00 |
| ChangeEvent_WithExpression | 12.619 ns | 1.7263 ns | 0.0946 ns |  0.35 | 0.0007 |      56 B |        1.00 |
| CreateChangeMetadata       | 35.578 ns | 6.6474 ns | 0.3644 ns |  1.00 | 0.0007 |      56 B |        1.00 |
