```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.13 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                     | Mean      | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------:|----------:|----------:|------:|-------:|----------:|------------:|
| CreateChangeEvent          | 18.652 ns | 2.7362 ns | 0.1500 ns |  0.62 | 0.0081 |     136 B |        2.43 |
| ChangeEvent_Equals         |  2.528 ns | 0.5266 ns | 0.0289 ns |  0.08 |      - |         - |        0.00 |
| ChangeEvent_WithExpression | 10.918 ns | 0.6880 ns | 0.0377 ns |  0.36 | 0.0033 |      56 B |        1.00 |
| CreateChangeMetadata       | 29.953 ns | 2.0704 ns | 0.1135 ns |  1.00 | 0.0033 |      56 B |        1.00 |
