// LiveCharts for the apps of any language that can call C. See README.md.
//
// - Use it from one thread, the one that calls lvc_init. The functions of the app are called in that thread, before the call that
//   needed them returns; "wake" is the only one that is called from any thread.
// - A text is UTF-16, with its length, it does not need a 0 at the end. NULL is no text.
// - What a function returns is valid until the next call, and nobody releases it: copy it.
// - A call that fails calls "set_error" before it returns, and returns 0 or NULL.
// - A chart, and an object of a chart, is a number, 0 is none.
#ifndef LIVECHARTS_H
#define LIVECHARTS_H

#include <stdint.h>

#ifdef __cplusplus
extern "C" {
typedef char16_t lvc_char;
#else
typedef uint16_t lvc_char;
#endif

// what LiveCharts asks to the app, all of them are required
typedef struct lvc_host {
    // something needs the thread of the app: call lvc_run_pending there, soon. It is called from ANY thread, do not call LiveCharts here
    void (*wake)(void);

    // the chart changed: call lvc_get_frame when the screen refreshes
    void (*request_frame)(int32_t chart);

    void (*set_error)(const lvc_char* message, int32_t length);

    // the font of the texts without one, it is returned with lvc_set_text
    void (*get_default_family)(void);

    // 1 when the app can draw with the font
    int32_t (*has_family)(const lvc_char* family, int32_t length);

    // writes 4 numbers, for a size of 2048: the ascent, the descent, the space between lines, and the height of a capital letter.
    // slant: 0 normal, 1 italic, 2 oblique
    void (*get_metrics)(const lvc_char* family, int32_t length, int32_t weight, int32_t slant, double* metrics);

    // writes the width of each character (a unicode code point), for a size of 512, and returns how many they are
    int32_t (*get_advances)(const lvc_char* family, int32_t family_length, int32_t weight, int32_t slant,
                            const lvc_char* text, int32_t text_length, int32_t* advances);

    // the number of a function that the JSON names, "@money", 0 when the chart does not have it. The app chooses the numbers.
    // While lvc_load runs, the chart is the one that it will return
    int32_t (*find_function)(int32_t chart, const lvc_char* name, int32_t length);

    // calls a function, kind says what the numbers and the objects are, see FunctionKind.cs; it returns with lvc_set_text, or nothing
    void (*call)(int32_t function, int32_t kind, const double* numbers, int32_t numbers_count, const int32_t* objects, int32_t objects_count);

    // calls the function of a "mapping", model is the item in JSON. It writes x, y, weight and returns 3, or x, high, open, close, low and
    // returns 5; 0 is a gap
    int32_t (*call_mapping)(int32_t function, const lvc_char* model, int32_t length, int32_t index, double* values);

    // calls the function of an animation
    double (*call_easing)(int32_t function, double progress);
} lvc_host;

// the first call. An app that starts again in the same process calls it again, the charts of before are unloaded
void lvc_init(const lvc_host* host);

// call it before the functions of "lvc_host" stop to exist, for example when the code of the app is reloaded: the timers do not call
// "wake" after this returns. It can be called from any thread. Nothing else can be called until the next lvc_init
void lvc_stop(void);

// runs what needs the thread of the app, after "wake"
void lvc_run_pending(void);

// the text that "get_default_family" or "call" returns, the last thing that they do
void lvc_set_text(const lvc_char* text, int32_t length);

// creates a chart, 0 when it fails. Then call lvc_resize
int32_t lvc_load(const lvc_char* json, int32_t length);
void lvc_unload(int32_t chart);

// the commands to draw, NULL when the last ones are still valid. DrawCommand.cs says what the numbers are.
// A chart with an animation changes in each frame: ask for the next one until it is NULL
const float* lvc_get_frame(int32_t chart, int32_t* count);

void lvc_resize(int32_t chart, float width, float height);

// the pointer, in the coordinates of the chart
void lvc_pointer_move(int32_t chart, float x, float y);
void lvc_pointer_down(int32_t chart, float x, float y, int32_t is_secondary);
void lvc_pointer_up(int32_t chart, float x, float y, int32_t is_secondary);
void lvc_pointer_leave(int32_t chart);

// a negative delta zooms in; 0 when the chart did not use it, then it is for the app, to scroll for example
int32_t lvc_wheel(int32_t chart, float x, float y, float delta);

// 1 when the fingers zoom or pan the chart, otherwise they are for the app
int32_t lvc_uses_touch(int32_t chart);
void lvc_pinch(int32_t chart, float x, float y, float scale);

// the object with an "id" in the JSON, NULL is the chart
int32_t lvc_get_object(int32_t chart, const lvc_char* id, int32_t length);

// operations in JSON: { "op": "add", "path": "values", "value": 5 }, target is the object of the ones without a "target".
// It returns the value of the last "get", in JSON
const lvc_char* lvc_apply(int32_t chart, int32_t target, const lvc_char* operations, int32_t operations_length, int32_t* length);

// a property of an object, the value is in JSON
void lvc_write(int32_t chart, int32_t target, const lvc_char* name, int32_t name_length, const lvc_char* value, int32_t value_length);

// reads a property, or one of its items when the index is not -1. It returns a JSON, "#5" for an object of the chart, "5{...}" for an
// object that is data, or "*3" for a list with 3 items; 5 is the number of the object
const lvc_char* lvc_read(int32_t chart, int32_t target, const lvc_char* name, int32_t name_length, int32_t index, int32_t* length);

// turns on, or off, one of the "visualStates" of the shape, or of the label, of a point
void lvc_set_state(int32_t chart, int32_t point, int32_t is_label, const lvc_char* name, int32_t name_length, int32_t is_on);

// how an object moves. properties: "x,y", or an empty text for all of them; duration: milliseconds, a negative one does not move;
// easing: the name of one of LiveCharts, or NULL to use a function of the app
void lvc_set_transition(int32_t chart, int32_t target, const lvc_char* properties, int32_t properties_length, double duration,
                        const lvc_char* easing, int32_t easing_length, int32_t function, int32_t repeat_times);

// the points in a place. strategy: "automatic", "exactMatch"...; find_point_for: "hoverEvent" or "pointerDownEvent"
const int32_t* lvc_get_points_at(int32_t chart, float x, float y, const lvc_char* strategy, int32_t strategy_length,
                                 const lvc_char* find_point_for, int32_t find_point_for_length, int32_t* count);

// the values of the axes in a place, [x, y] in JSON
const lvc_char* lvc_scale_pixels_to_data(int32_t chart, double x, double y, int32_t x_axis_index, int32_t y_axis_index, int32_t* length);

// the place of two values of the axes, it writes x and y; 0 when it fails
int32_t lvc_scale_data_to_pixels(int32_t chart, double x, double y, int32_t x_axis_index, int32_t y_axis_index, double* pixels);

// the axes have always the same limits, they can be in different charts
void lvc_set_shared_axes(const int32_t* axes, int32_t count);

// turns a globe
void lvc_rotate_to(int32_t chart, double longitude, double latitude, int32_t duration_ms);

#ifdef __cplusplus
}
#endif

#endif
