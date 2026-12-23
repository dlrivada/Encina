```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 3.84GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.15 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                     | Mean      | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------:|----------:|----------:|------:|-------:|----------:|------------:|
| CreateChangeEvent          | 14.243 ns | 1.6192 ns | 0.0888 ns |  0.49 | 0.0081 |     136 B |        2.43 |
| ChangeEvent_Equals         |  2.291 ns | 0.6653 ns | 0.0365 ns |  0.08 |      - |         - |        0.00 |
| ChangeEvent_WithExpression |  9.300 ns | 0.4707 ns | 0.0258 ns |  0.32 | 0.0033 |      56 B |        1.00 |
| CreateChangeMetadata       | 29.338 ns | 6.4201 ns | 0.3519 ns |  1.00 | 0.0033 |      56 B |        1.00 |
