```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.66GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.5 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean         | Error        | StdDev     | Ratio    | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |-------------:|-------------:|-----------:|---------:|--------:|-------:|-------:|----------:|------------:|
| CompiledDelegate        |     21.51 ns |    12.469 ns |   0.683 ns |     1.51 |    0.04 | 0.0048 |      - |      80 B |        1.00 |
| DirectCall              |     14.23 ns |     1.224 ns |   0.067 ns |     1.00 |    0.00 | 0.0048 |      - |      80 B |        1.00 |
| ExpressionCompilation   | 54,751.63 ns | 3,245.164 ns | 177.878 ns | 3,846.50 |   19.04 | 0.3052 | 0.2441 |    5287 B |       66.09 |
| GenericTypeConstruction |     93.15 ns |    23.888 ns |   1.309 ns |     6.54 |    0.08 | 0.0086 |      - |     144 B |        1.80 |
| MethodInfoInvoke        |     61.58 ns |    36.275 ns |   1.988 ns |     4.33 |    0.12 | 0.0086 |      - |     144 B |        1.80 |
